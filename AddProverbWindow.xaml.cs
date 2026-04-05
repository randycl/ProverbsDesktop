using Microsoft.Data.Sqlite;
using System;
using System.Windows;

namespace ProverbsDesktop
{
    public partial class AddProverbWindow : Window
    {
        private const string ConnStr = "Data Source=proverbs.db";
        private ProverbView? _editingProverb;

        public AddProverbWindow()
        {
            InitializeComponent();
        }

        public AddProverbWindow(ProverbView proverbToEdit)
        {
            InitializeComponent();
            _editingProverb = proverbToEdit;

            // Pre-fill fields
            RefBox.Text = proverbToEdit.Reference;
            TextBoxProverb.Text = proverbToEdit.Text;
            CatBox.Text = proverbToEdit.Categories;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_editingProverb == null)
                {
                    AddProverb();
                }
                else
                {
                    UpdateProverb();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error during save:\n\n" + ex.ToString());
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // -----------------------------
        // DATABASE OPERATIONS (LOCAL)
        // -----------------------------

        private void AddProverb()
        {
            string reference = RefBox.Text.Trim();
            string text = TextBoxProverb.Text.Trim();
            var categories = CatBox.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (reference == "" || text == "")
            {
                MessageBox.Show("Reference and text are required.");
                return;
            }

            using var conn = new SqliteConnection(ConnStr);
            conn.Open();

            var insert = conn.CreateCommand();
            insert.CommandText = "INSERT INTO Proverbs (reference, text) VALUES ($r, $t)";
            insert.Parameters.AddWithValue("$r", reference);
            insert.Parameters.AddWithValue("$t", text);
            insert.ExecuteNonQuery();
            long proverbId = GetLastInsertId(conn);
            // Insert categories
            foreach (var cat in categories)
            {
                int catId = GetOrCreateCategoryId(conn, cat);
                var link = conn.CreateCommand();
                link.CommandText = "INSERT OR IGNORE INTO ProverbCategories (proverb_id, category_id) VALUES ($p, $c)";
                link.Parameters.AddWithValue("$p", proverbId);
                link.Parameters.AddWithValue("$c", catId);
                link.ExecuteNonQuery();
            }
        }

        private void UpdateProverb()
        {
            using var conn = new SqliteConnection(ConnStr);
            conn.Open();

            // 1. Update the proverb text
            var update = conn.CreateCommand();
            update.CommandText = @"
        UPDATE Proverbs
        SET reference = $ref,
            text = $text
        WHERE id = $id;
    ";
            update.Parameters.AddWithValue("$ref", RefBox.Text);
            update.Parameters.AddWithValue("$text", TextBoxProverb.Text);
            update.Parameters.AddWithValue("$id", _editingProverb!.Id);
            update.ExecuteNonQuery();

            // 2. Delete old categories
            var delete = conn.CreateCommand();
            delete.CommandText = "DELETE FROM ProverbCategories WHERE proverb_id = $id;";
            delete.Parameters.AddWithValue("$id", _editingProverb.Id);
            delete.ExecuteNonQuery();

            // 3. Insert new categories
            var categories = CatBox.Text.Split(',')
                                        .Select(c => c.Trim())
                                        .Where(c => c.Length > 0);

            foreach (var cat in categories)
            {
                int catId = GetOrCreateCategoryId(conn, cat);

                var insert = conn.CreateCommand();
                insert.CommandText = @"
            INSERT OR IGNORE INTO ProverbCategories (proverb_id, category_id)
            VALUES ($pid, $cid);
        ";
                insert.Parameters.AddWithValue("$pid", _editingProverb.Id);
                insert.Parameters.AddWithValue("$cid", catId);
                insert.ExecuteNonQuery();
            }
        }

        // Utility helpers (still valid)
        private static long GetLastInsertId(SqliteConnection conn)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT last_insert_rowid();";
            return (long)(cmd.ExecuteScalar() ?? 0);
        }

        private static int GetOrCreateCategoryId(SqliteConnection conn, string name)
        {
            var select = conn.CreateCommand();
            select.CommandText = "SELECT id FROM Categories WHERE name = $n";
            select.Parameters.AddWithValue("$n", name);

            var result = select.ExecuteScalar();
            if (result != null)
                return Convert.ToInt32(result);

            var insert = conn.CreateCommand();
            insert.CommandText = "INSERT INTO Categories (name) VALUES ($n)";
            insert.Parameters.AddWithValue("$n", name);
            insert.ExecuteNonQuery();

            return (int)GetLastInsertId(conn);
        }
    }
}