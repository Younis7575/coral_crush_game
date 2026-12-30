#if UNITY_EDITOR || !UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace EndlessRunner
{
    /// <summary>Desktop connection through the system sqlite3 library. Used by the editor and the tests.</summary>
    public sealed class NativeSqlDatabase : ISqlDatabase
    {
        private const string Lib = "sqlite3"; private const int Row = 100, Done = 101, OpenFlags = 0x2 | 0x4; private static readonly IntPtr Transient = new IntPtr(-1);
        [DllImport(Lib)] private static extern int sqlite3_open_v2(byte[] file, out IntPtr db, int flags, IntPtr vfs);
        [DllImport(Lib)] private static extern int sqlite3_close_v2(IntPtr db);
        [DllImport(Lib)] private static extern int sqlite3_busy_timeout(IntPtr db, int ms);
        [DllImport(Lib)] private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int n, out IntPtr st, IntPtr tail);
        [DllImport(Lib)] private static extern int sqlite3_step(IntPtr st);
        [DllImport(Lib)] private static extern int sqlite3_finalize(IntPtr st);
        [DllImport(Lib)] private static extern int sqlite3_changes(IntPtr db);
        [DllImport(Lib)] private static extern IntPtr sqlite3_errmsg(IntPtr db);
        [DllImport(Lib)] private static extern int sqlite3_bind_int64(IntPtr st, int i, long v);
        [DllImport(Lib)] private static extern int sqlite3_bind_double(IntPtr st, int i, double v);
        [DllImport(Lib)] private static extern int sqlite3_bind_null(IntPtr st, int i);
        [DllImport(Lib)] private static extern int sqlite3_bind_text(IntPtr st, int i, byte[] v, int n, IntPtr free);
        [DllImport(Lib)] private static extern int sqlite3_column_count(IntPtr st);
        [DllImport(Lib)] private static extern int sqlite3_column_type(IntPtr st, int i);
        [DllImport(Lib)] private static extern long sqlite3_column_int64(IntPtr st, int i);
        [DllImport(Lib)] private static extern double sqlite3_column_double(IntPtr st, int i);
        [DllImport(Lib)] private static extern IntPtr sqlite3_column_text(IntPtr st, int i);
        [DllImport(Lib)] private static extern int sqlite3_column_bytes(IntPtr st, int i);
        private IntPtr db;

        public NativeSqlDatabase(string path)
        {
            if (sqlite3_open_v2(Utf8(path), out db, OpenFlags, IntPtr.Zero) != 0) { string m = Error(); Dispose(); throw new SqlException("Cannot open database: " + m); }
            sqlite3_busy_timeout(db, 3000);
        }
        public int Execute(string sql, params object[] args) { Run(sql, args, null); return sqlite3_changes(db); }
        public List<object[]> Query(string sql, params object[] args) { var rows = new List<object[]>(); Run(sql, args, rows); return rows; }
        public void Begin() => Execute("BEGIN IMMEDIATE");
        public void Commit() => Execute("COMMIT");
        public void Rollback() => Execute("ROLLBACK");
        public void Dispose() { if (db == IntPtr.Zero) return; sqlite3_close_v2(db); db = IntPtr.Zero; }

        private void Run(string sql, object[] args, List<object[]> rows)
        {
            if (db == IntPtr.Zero) throw new SqlException("Database is closed");
            if (sqlite3_prepare_v2(db, Utf8(sql), -1, out var st, IntPtr.Zero) != 0) throw new SqlException(Error() + " in: " + sql);
            try
            {
                for (int i = 0; i < args.Length; i++) if (Bind(st, i + 1, args[i]) != 0) throw new SqlException(Error());
                int r; while ((r = sqlite3_step(st)) == Row) if (rows != null) rows.Add(Read(st));
                if (r != Done) throw new SqlException(Error() + " in: " + sql);
            }
            finally { sqlite3_finalize(st); }
        }
        private static int Bind(IntPtr st, int i, object v)
        {
            switch (v)
            {
                case null: return sqlite3_bind_null(st, i);
                case string s: var b = Encoding.UTF8.GetBytes(s); return sqlite3_bind_text(st, i, b, b.Length, Transient);
                case double d: return sqlite3_bind_double(st, i, d);
                case float f: return sqlite3_bind_double(st, i, f);
                default: return sqlite3_bind_int64(st, i, Convert.ToInt64(v));
            }
        }
        private static object[] Read(IntPtr st)
        {
            var r = new object[sqlite3_column_count(st)];
            for (int i = 0; i < r.Length; i++)
                switch (sqlite3_column_type(st, i))
                {
                    case 1: r[i] = sqlite3_column_int64(st, i); break;
                    case 2: r[i] = sqlite3_column_double(st, i); break;
                    case 5: r[i] = null; break;
                    default: var p = sqlite3_column_text(st, i); var b = new byte[sqlite3_column_bytes(st, i)]; if (b.Length > 0) Marshal.Copy(p, b, 0, b.Length); r[i] = Encoding.UTF8.GetString(b); break;
                }
            return r;
        }
        private string Error() => db == IntPtr.Zero ? "no connection" : Marshal.PtrToStringAnsi(sqlite3_errmsg(db));
        private static byte[] Utf8(string s) => Encoding.UTF8.GetBytes(s + "\0");
    }
}
#endif
