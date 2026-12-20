using System;
using System.Data.SQLite;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using DevExpress.Skins;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using HalisahaRezervasyon.Entities;
using HalisahaRezervasyon.Repositories;
using HalisahaRezervasyon.Services;

namespace HalisahaRezervasyon
{
    internal static partial class UiTests
    {
        internal static int Run(string suite)
        {
            var test = Path.Combine(Path.GetTempPath(), "halisaha-matchday-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(test);
            try
            {
                var database = new SqliteDatabase(Path.Combine(test, "test.db"));
                database.Hazirla();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                switch (suite)
                {
                    case "Setup": Setup(test, database); break;
                    case "Subscription": Subscription(test, database); break;
                    case "Notification": Notification(test, database); break;
                    case "Workflow": Workflow(test, database); break;
                    case "Price": Price(test, database); break;
                    default: throw new ArgumentException(suite);
                }
                return 0;
            }
            catch (Exception hata)
            {
                Console.Error.WriteLine(hata);
                return 1;
            }
            finally
            {
                SQLiteConnection.ClearAllPools();
                Directory.Delete(test, true);
            }
        }

        private static TimeSpan Saat(int h) => TimeSpan.FromHours(h);
        private static System.Collections.Generic.IEnumerable<Control> Controls(Control form)
            => form.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(Controls(c)));

        private static T Field<T>(object hedef, string ad)
            => (T)hedef.GetType().GetField(ad, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hedef);

        private static void Invoke(object hedef, string ad, params object[] values)
            => hedef.GetType().GetMethod(ad, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hedef, values);

        private static void Check(bool sonuc, string message)
        {
            if (!sonuc) throw new InvalidOperationException(message);
            Console.WriteLine("PASS " + message);
        }

        private static void Reject<T>(Action action, string message) where T : Exception
        {
            try { action(); }
            catch (T) { Check(true, message); return; }
            throw new InvalidOperationException(message);
        }
    }
}
