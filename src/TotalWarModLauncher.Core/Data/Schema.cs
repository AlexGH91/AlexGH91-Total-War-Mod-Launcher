using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;

namespace TotalWarModLauncher.Core.Data
{
    /// <summary>Column types we know how to decode.</summary>
    public enum FieldType
    {
        Boolean,
        F32,
        F64,
        I16,
        I32,
        I64,
        ColourRGB,
        StringU8,
        StringU16,
        OptionalI16,
        OptionalI32,
        OptionalI64,
        OptionalStringU8,
        OptionalStringU16,
        SequenceU16,
        SequenceU32,
    }

    /// <summary>One column of a table definition.</summary>
    public sealed class FieldDefinition
    {
        public string Name { get; set; }
        public FieldType Type { get; set; }
        public bool IsKey { get; set; }

        /// <summary>For sequence fields: the definition of the nested table.</summary>
        public TableDefinition Sequence { get; set; }

        /// <summary>
        /// The table this column points to (without "_tables"), e.g. character_traits.icon -> trait_categories.
        /// A value that doesn't exist there is a classic campaign crash. Null when the column isn't a reference.
        /// </summary>
        public string RefTable { get; set; }
        public string RefColumn { get; set; }

        /// <summary>The column holds a file path (pictures and such), according to RPFM.</summary>
        public bool IsFilename { get; set; }
    }

    /// <summary>One version of a table layout (tables change between patches).</summary>
    public sealed class TableDefinition
    {
        public int Version { get; set; }
        public List<FieldDefinition> Fields { get; set; }

        public TableDefinition()
        {
            Fields = new List<FieldDefinition>();
        }

        /// <summary>Indexes of the key columns.</summary>
        public int[] KeyColumns()
        {
            return Fields.Select((field, index) => new { field, index })
                .Where(item => item.field.IsKey)
                .Select(item => item.index)
                .ToArray();
        }
    }

    /// <summary>
    /// Table layouts of one game, so we can decode DB files.
    ///
    /// Comes from the RPFM schemas (https://github.com/Frodo45127/rpfm-schemas, MIT License), converted to JSON and
    /// embedded in the dll. If a table fails to decode after a game patch, this is the file to update.
    /// </summary>
    public sealed class Schema
    {
        private const string ResourcePrefix = "TotalWarModLauncher.Core.Resources.";

        // One schema per game, loaded the first time somebody asks for it.
        private static readonly Dictionary<string, Schema> loaded = new Dictionary<string, Schema>(StringComparer.Ordinal);

        /// <summary>
        /// Columns the RPFM schema doesn't mark as key but the game clearly treats as part of it: without them, rows that
        /// happily live together in one table (same effect for two different campaigns, say) look like the same row.
        /// </summary>
        private static readonly Dictionary<string, string[]> ExtraKeyColumns = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "campaign_difficulty_handicap_effects_tables", new[] { "optional_campaign_key" } },
            { "unit_variants_colours_tables", new[] { "soldier_type" } },
        };

        private readonly Dictionary<string, List<TableDefinition>> tables;

        /// <summary>The embedded Rome II schema, loaded once.</summary>
        public static Schema Rome2 { get { return For(Game.GameInfo.Rome2); } }

        /// <summary>The embedded schema of a game, loaded once.</summary>
        public static Schema For(Game.GameInfo game)
        {
            lock (loaded)
            {
                Schema schema;
                if (!loaded.TryGetValue(game.SchemaResource, out schema))
                {
                    schema = LoadEmbedded(game.SchemaResource);
                    loaded[game.SchemaResource] = schema;
                }

                return schema;
            }
        }

        public int TableCount { get { return tables.Count; } }

        public Schema(Dictionary<string, List<TableDefinition>> tables)
        {
            this.tables = tables;
        }

        /// <summary>Every known version of a table (empty list if we've never heard of it).</summary>
        public IReadOnlyList<TableDefinition> Definitions(string tableName)
        {
            List<TableDefinition> definitions;
            return tables.TryGetValue(tableName, out definitions) ? definitions : new List<TableDefinition>();
        }

        /// <summary>Load "schema_x.json" or "schema_x.json.gz" from the dll's resources.</summary>
        public static Schema LoadEmbedded(string resource)
        {
            Assembly assembly = typeof(Schema).Assembly;
            using (Stream stream = assembly.GetManifestResourceStream(ResourcePrefix + resource))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException("Embedded schema not found: " + resource);
                }

                Stream json = resource.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
                    ? new System.IO.Compression.GZipStream(stream, System.IO.Compression.CompressionMode.Decompress)
                    : stream;
                using (var reader = new StreamReader(json))
                {
                    return FromJson(reader.ReadToEnd());
                }
            }
        }

        public static Schema FromJson(string json)
        {
            var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 256 };
            var root = (Dictionary<string, object>)serializer.DeserializeObject(json);
            var tablesJson = (Dictionary<string, object>)root["Tables"];
            var tables = new Dictionary<string, List<TableDefinition>>(StringComparer.Ordinal);

            foreach (KeyValuePair<string, object> table in tablesJson)
            {
                var definitions = ((object[])table.Value)
                    .Select(definition => ParseDefinition((Dictionary<string, object>)definition))
                    .ToList();

                string[] extraKeys;
                if (ExtraKeyColumns.TryGetValue(table.Key, out extraKeys))
                {
                    foreach (FieldDefinition field in definitions.SelectMany(definition => definition.Fields).Where(field => extraKeys.Contains(field.Name)))
                    {
                        field.IsKey = true;
                    }
                }

                tables[table.Key] = definitions;
            }

            return new Schema(tables);
        }

        private static TableDefinition ParseDefinition(Dictionary<string, object> json)
        {
            var definition = new TableDefinition { Version = Convert.ToInt32(json["Version"]) };
            foreach (object fieldObject in (object[])json["Fields"])
            {
                var fieldJson = (Dictionary<string, object>)fieldObject;
                var field = new FieldDefinition
                {
                    Name = (string)fieldJson["Name"],
                    IsKey = (bool)fieldJson["IsKey"],
                };

                object reference;
                if (fieldJson.TryGetValue("Ref", out reference) && reference is object[] && ((object[])reference).Length == 2)
                {
                    field.RefTable = (string)((object[])reference)[0];
                    field.RefColumn = (string)((object[])reference)[1];
                }

                object isFilename;
                field.IsFilename = fieldJson.TryGetValue("IsFilename", out isFilename) && isFilename is bool && (bool)isFilename;

                object type = fieldJson["Type"];
                var typeName = type as string;
                if (typeName != null)
                {
                    field.Type = (FieldType)Enum.Parse(typeof(FieldType), typeName);
                }
                else
                {
                    // Sequence fields look like { "SequenceU16": { definition } }
                    var sequence = ((Dictionary<string, object>)type).First();
                    field.Type = (FieldType)Enum.Parse(typeof(FieldType), sequence.Key);
                    field.Sequence = ParseDefinition((Dictionary<string, object>)sequence.Value);
                }

                definition.Fields.Add(field);
            }

            return definition;
        }
    }
}
