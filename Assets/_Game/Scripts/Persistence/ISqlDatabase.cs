using System;
using System.Collections.Generic;

namespace EndlessRunner
{
    /// <summary>Any failure reported by the SQLite engine.</summary>
    public sealed class SqlException : Exception { public SqlException(string message, Exception inner = null) : base(message, inner) { } }

    /// <summary>One SQLite connection. Every value is bound as a parameter, never written into the SQL text.</summary>
    public interface ISqlDatabase : IDisposable
    {
        /// <summary>Runs a statement and returns the number of rows it changed.</summary>
        int Execute(string sql, params object[] args);
        /// <summary>Runs a query. Cells are long, double, string or null.</summary>
        List<object[]> Query(string sql, params object[] args);
        void Begin();
        void Commit();
        void Rollback();
    }

    /// <summary>Opens the SQLite engine that ships with the operating system.</summary>
    public static class SqlDatabase
    {
        public static ISqlDatabase Open(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidSqlDatabase(path);
#else
            return new NativeSqlDatabase(path);
#endif
        }
    }
}
