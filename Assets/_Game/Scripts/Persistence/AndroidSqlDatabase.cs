#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Android connection through the platform's own android.database.sqlite classes.</summary>
    public sealed class AndroidSqlDatabase : ISqlDatabase
    {
        private static readonly string[] None = new string[0];
        private AndroidJavaObject db;

        public AndroidSqlDatabase(string path)
        {
            // The factory argument is null, so the overload is chosen by its exact JNI signature.
            using var type = new AndroidJavaClass("android.database.sqlite.SQLiteDatabase");
            var method = AndroidJNI.GetStaticMethodID(type.GetRawClass(), "openOrCreateDatabase", "(Ljava/lang/String;Landroid/database/sqlite/SQLiteDatabase$CursorFactory;)Landroid/database/sqlite/SQLiteDatabase;");
            var file = AndroidJNI.NewStringUTF(path); var result = AndroidJNI.CallStaticObjectMethod(type.GetRawClass(), method, new[] { new jvalue { l = file }, new jvalue { l = IntPtr.Zero } });
            bool failed = AndroidJNI.ExceptionOccurred() != IntPtr.Zero; if (failed) AndroidJNI.ExceptionClear();
            AndroidJNI.DeleteLocalRef(file); if (failed || result == IntPtr.Zero) throw new SqlException("Cannot open database");
            db = new AndroidJavaObject(result); AndroidJNI.DeleteLocalRef(result); db.Call("setForeignKeyConstraintsEnabled", true);
        }

        public int Execute(string sql, params object[] args)
        {
            try
            {
                using var st = Db.Call<AndroidJavaObject>("compileStatement", sql);
                try
                {
                    for (int i = 0; i < args.Length; i++)
                        switch (args[i])
                        {
                            case null: st.Call("bindNull", i + 1); break;
                            case string s: st.Call("bindString", i + 1, s); break;
                            case double d: st.Call("bindDouble", i + 1, d); break;
                            case float f: st.Call("bindDouble", i + 1, (double)f); break;
                            default: st.Call("bindLong", i + 1, Convert.ToInt64(args[i])); break;
                        }
                    return st.Call<int>("executeUpdateDelete");
                }
                finally { st.Call("close"); }
            }
            catch (AndroidJavaException e) { throw new SqlException(e.Message + " in: " + sql, e); }
        }

        public List<object[]> Query(string sql, params object[] args)
        {
            var text = args.Length == 0 ? None : Array.ConvertAll(args, a => Convert.ToString(a, System.Globalization.CultureInfo.InvariantCulture)); var rows = new List<object[]>();
            try
            {
                using var c = Db.Call<AndroidJavaObject>("rawQuery", sql, text);
                try
                {
                    int n = c.Call<int>("getColumnCount");
                    while (c.Call<bool>("moveToNext"))
                    {
                        var r = new object[n];
                        for (int i = 0; i < n; i++) { int t = c.Call<int>("getType", i); if (t == 1) r[i] = c.Call<long>("getLong", i); else if (t == 2) r[i] = c.Call<double>("getDouble", i); else if (t != 0) r[i] = c.Call<string>("getString", i); }
                        rows.Add(r);
                    }
                }
                finally { c.Call("close"); }
            }
            catch (AndroidJavaException e) { throw new SqlException(e.Message + " in: " + sql, e); }
            return rows;
        }

        public void Begin() => Guard(() => Db.Call("beginTransactionNonExclusive"));
        public void Commit() => Guard(() => { Db.Call("setTransactionSuccessful"); Db.Call("endTransaction"); });
        public void Rollback() => Guard(() => { if (Db.Call<bool>("inTransaction")) Db.Call("endTransaction"); });
        public void Dispose() { if (db == null) return; try { db.Call("close"); } catch (AndroidJavaException e) { Debug.LogWarning("Database close: " + e.Message); } db.Dispose(); db = null; }
        private AndroidJavaObject Db => db ?? throw new SqlException("Database is closed");
        private static void Guard(Action a) { try { a(); } catch (AndroidJavaException e) { throw new SqlException(e.Message, e); } }
    }
}
#endif
