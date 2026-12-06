using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using TotalWarModLauncher.Core.Binary;

namespace TotalWarModLauncher.Core.Data
{
    /// <summary>
    /// One decoded DB file (anything under "db/table_name/"). Mods usually add their own file per table
    /// instead of replacing the vanilla one, that's why we talk about "fragments".
    ///
    /// Format from RPFM (https://github.com/Frodo45127/rpfm), rpfm_lib/src/files/db and files/table.
    /// </summary>
    public sealed class DbTable
    {
        private static readonly byte[] GuidMarker = { 253, 254, 252, 255 };
        private static readonly byte[] VersionMarker = { 252, 253, 254, 255 };

        public string TableName { get; private set; }
        public string Guid { get; private set; }
        public int Version { get; private set; }
        public TableDefinition Definition { get; private set; }
        public List<object[]> Rows { get; private set; }

        /// <summary>Where the row count is. Everything before it is header (GUID, version...).</summary>
        public int CountOffset { get; private set; }

        /// <summary>Byte offset of every row. A row ends where the next one starts (the last one at the end of the data).</summary>
        public List<int> RowStarts { get; private set; }

        private DbTable()
        {
        }

        /// <summary>
        /// Just the header: version and row count, without decoding anything. Cheap enough to run on every vanilla
        /// table. Returns false if the data doesn't even look like a DB table.
        /// </summary>
        public static bool TryReadHeader(byte[] data, out int version, out int rowCount)
        {
            version = 0;
            rowCount = 0;
            try
            {
                using (var stream = new MemoryStream(data, false))
                using (var reader = new BinaryReader(stream))
                {
                    if (StartsWith(reader, GuidMarker))
                    {
                        reader.ReadSizedStringU16();
                    }

                    version = StartsWith(reader, VersionMarker) ? reader.ReadInt32() : 0;
                    reader.ReadStrictBool();
                    rowCount = (int)Math.Min(int.MaxValue, reader.ReadUInt32());
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>"db/units_tables/my_file" -> "units_tables". Null if it isn't a DB file.</summary>
        public static string TableNameFromPath(string path)
        {
            string[] split = path.Split('/');
            if (split.Length == 3 && string.Equals(split[0], "db", StringComparison.OrdinalIgnoreCase) && split[1].Length > 0 && split[2].Length > 0)
            {
                return split[1];
            }

            return null;
        }

        public static DbTable Decode(byte[] data, string tableName, Schema schema)
        {
            using (var stream = new MemoryStream(data, false))
            using (var reader = new BinaryReader(stream))
            {
                if (data.Length < 5)
                {
                    throw new InvalidDataException("Not a DB table.");
                }

                var table = new DbTable { TableName = tableName, Guid = string.Empty };

                if (StartsWith(reader, GuidMarker))
                {
                    table.Guid = reader.ReadSizedStringU16();
                }

                table.Version = StartsWith(reader, VersionMarker) ? reader.ReadInt32() : 0;

                reader.ReadStrictBool();
                table.CountOffset = (int)stream.Position;
                uint entryCount = reader.ReadUInt32();
                long rowsStart = stream.Position;

                IReadOnlyList<TableDefinition> definitions = schema.Definitions(tableName);
                if (definitions.Count == 0)
                {
                    throw new InvalidDataException(entryCount == 0 ? "Empty table without definition." : "No definition for table " + tableName + ".");
                }

                // Old version 0 tables don't say which layout they use. Try the candidates and take the first one that reads the whole file.
                IEnumerable<TableDefinition> candidates = table.Version == 0
                    ? definitions.Where(definition => definition.Version < 1)
                    : definitions.Where(definition => definition.Version == table.Version);

                string lastError = "No definition for version " + table.Version + " of table " + tableName + ".";
                foreach (TableDefinition candidate in candidates)
                {
                    stream.Position = rowsStart;
                    try
                    {
                        var starts = new List<int>();
                        List<object[]> rows = DecodeRows(reader, candidate, entryCount, starts);
                        if (stream.Position != stream.Length)
                        {
                            lastError = "Table decoded only partially (" + stream.Position + " of " + stream.Length + " bytes).";
                            continue;
                        }

                        table.Definition = candidate;
                        table.Rows = rows;
                        table.RowStarts = starts;
                        return table;
                    }
                    catch (Exception error)
                    {
                        if (error is InvalidDataException || error is EndOfStreamException)
                        {
                            lastError = error.Message;
                            continue;
                        }

                        throw;
                    }
                }

                throw new InvalidDataException(lastError);
            }
        }

        /// <summary>Key of each row (key columns glued together). Null for tables without keys.</summary>
        public List<string> Keys()
        {
            int[] keyColumns = Definition.KeyColumns();
            if (keyColumns.Length == 0)
            {
                return null;
            }

            return Rows.Select(row => string.Join(" | ", keyColumns.Select(column => ValueToString(row[column])))).ToList();
        }

        /// <summary>
        /// New table file with the same header and only these rows, copied byte for byte. Nothing is re-encoded,
        /// so what ends up in the patch is exactly what the mod author wrote.
        /// </summary>
        public byte[] BuildSubset(byte[] originalData, IEnumerable<int> rowIndexes)
        {
            return BuildSubset(originalData, CountOffset, RowStarts, rowIndexes);
        }

        internal static byte[] BuildSubset(byte[] originalData, int countOffset, List<int> rowStarts, IEnumerable<int> rowIndexes)
        {
            List<int> indexes = rowIndexes.Distinct().OrderBy(index => index).ToList();
            using (var output = new MemoryStream())
            using (var writer = new BinaryWriter(output))
            {
                writer.Write(originalData, 0, countOffset);
                writer.Write((uint)indexes.Count);
                foreach (int index in indexes)
                {
                    int start = rowStarts[index];
                    int end = index + 1 < rowStarts.Count ? rowStarts[index + 1] : originalData.Length;
                    writer.Write(originalData, start, end - start);
                }

                writer.Flush();
                return output.ToArray();
            }
        }

        /// <summary>Value to string, the same way for display and for keys.</summary>
        public static string ValueToString(object value)
        {
            if (value == null) return string.Empty;
            if (value is bool) return (bool)value ? "true" : "false";
            if (value is float) return ((float)value).ToString("0.0000", CultureInfo.InvariantCulture);
            if (value is double) return ((double)value).ToString("0.0000", CultureInfo.InvariantCulture);
            var formattable = value as IFormattable;
            if (formattable != null) return formattable.ToString(null, CultureInfo.InvariantCulture);
            return value.ToString();
        }

        private static bool StartsWith(BinaryReader reader, byte[] marker)
        {
            long position = reader.BaseStream.Position;
            byte[] bytes = reader.ReadBytes(marker.Length);
            if (bytes.Length == marker.Length && bytes.SequenceEqual(marker))
            {
                return true;
            }

            reader.BaseStream.Position = position;
            return false;
        }

        private static List<object[]> DecodeRows(BinaryReader reader, TableDefinition definition, uint entryCount, List<int> starts = null)
        {
            // Don't size the list from the count in the file: a broken table could claim billions of rows.
            var rows = new List<object[]>((int)Math.Min(entryCount, 4096));
            for (uint row = 0; row < entryCount; row++)
            {
                if (starts != null)
                {
                    starts.Add((int)reader.BaseStream.Position);
                }

                var values = new object[definition.Fields.Count];
                for (int column = 0; column < values.Length; column++)
                {
                    values[column] = DecodeField(reader, definition.Fields[column]);
                }

                rows.Add(values);
            }

            return rows;
        }

        private static object DecodeField(BinaryReader reader, FieldDefinition field)
        {
            switch (field.Type)
            {
                case FieldType.Boolean: return reader.ReadStrictBool();
                case FieldType.F32: return reader.ReadSingle();
                case FieldType.F64: return reader.ReadDouble();
                case FieldType.I16: return reader.ReadInt16();
                case FieldType.I32: return reader.ReadInt32();
                case FieldType.I64: return reader.ReadInt64();
                case FieldType.ColourRGB: return reader.ReadUInt32().ToString("X6", CultureInfo.InvariantCulture);
                case FieldType.StringU8: return reader.ReadSizedStringU8();
                case FieldType.StringU16: return reader.ReadSizedStringU16();
                case FieldType.OptionalI16: reader.ReadStrictBool(); return reader.ReadInt16();
                case FieldType.OptionalI32: reader.ReadStrictBool(); return reader.ReadInt32();
                case FieldType.OptionalI64: reader.ReadStrictBool(); return reader.ReadInt64();
                case FieldType.OptionalStringU8: return reader.ReadOptionalStringU8();
                case FieldType.OptionalStringU16: return reader.ReadOptionalStringU16();
                case FieldType.SequenceU16:
                {
                    uint count = reader.ReadUInt16();
                    DecodeRows(reader, field.Sequence, count);
                    return "[" + count + " entries]";
                }
                case FieldType.SequenceU32:
                {
                    uint count = reader.ReadUInt32();
                    DecodeRows(reader, field.Sequence, count);
                    return "[" + count + " entries]";
                }
                default:
                    throw new InvalidDataException("Unknown field type " + field.Type);
            }
        }
    }
}
