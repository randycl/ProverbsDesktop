using Microsoft.Data.Sqlite;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;

namespace ProverbsDesktop
{
    public partial class MainWindow : Window
    {
        private const string ConnStr = "Data Source=proverbs.db";
        public ObservableCollection<ProverbView> Proverbs { get; set; } = new();
        public MainWindow()
        {
            //MessageBox.Show("Before InitializeComponent");

            try
            {
                InitializeComponent();
            }
            catch (Exception ex)
            {
                MessageBox.Show("InitializeComponent failed:\n\n" + ex.ToString());
                throw;
            }

            //MessageBox.Show("After InitializeComponent");

            EnsureDatabase();
            LoadCategories();
            LoadProverbs();
            ProverbsGrid.ItemsSource = Proverbs;
        }
        private void EnsureDatabase()
        {
            using var conn = new SqliteConnection(ConnStr);
            conn.Open();
            string sql1 = @"CREATE TABLE IF NOT EXISTS Proverbs (
                                id INTEGER PRIMARY KEY AUTOINCREMENT,
                                reference TEXT NOT NULL,
                                text TEXT NOT NULL
                            );";
            string sql2 = @"CREATE TABLE IF NOT EXISTS Categories (
                                id INTEGER PRIMARY KEY AUTOINCREMENT,
                                name TEXT NOT NULL UNIQUE
                            );";
            string sql3 = @"CREATE TABLE IF NOT EXISTS ProverbCategories (
                                proverb_id INTEGER NOT NULL,
                                category_id INTEGER NOT NULL,
                                PRIMARY KEY (proverb_id, category_id)
                            );";
            conn.Execute(sql1);
            conn.Execute(sql2);
            conn.Execute(sql3);
        }

        private void LoadCategories()
        {
            using var conn = new SqliteConnection(ConnStr);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT name FROM Categories ORDER BY name;";

            var categories = new List<string> { "All" };

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                categories.Add(reader.GetString(0));
            }

            CategoryFilterBox.ItemsSource = categories;
            CategoryFilterBox.SelectedIndex = 0; // default to "All"
        }

        private void LoadProverbsByCategory(string category)
        {
            Proverbs.Clear();

            using var conn = new SqliteConnection(ConnStr);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        SELECT p.id, p.reference, p.text,
               GROUP_CONCAT(c.name, ', ')
        FROM Proverbs p
        JOIN ProverbCategories pc ON p.id = pc.proverb_id
        JOIN Categories c ON c.id = pc.category_id
        WHERE c.name = $cat
        GROUP BY p.id
        ORDER BY p.id;
    ";

            cmd.Parameters.AddWithValue("$cat", category);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Proverbs.Add(new ProverbView
                {
                    Id = reader.GetInt32(0),
                    Reference = reader.GetString(1),
                    Text = reader.GetString(2),
                    Categories = reader.IsDBNull(3) ? "" : reader.GetString(3)
                });
            }
        }

        private void LoadProverbs()
        {
            Proverbs.Clear();
            using var conn = new SqliteConnection(ConnStr);
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT p.id, p.reference, p.text,
                       GROUP_CONCAT(c.name, ', ')
                FROM Proverbs p
                LEFT JOIN ProverbCategories pc ON p.id = pc.proverb_id
                LEFT JOIN Categories c ON c.id = pc.category_id
                GROUP BY p.id
                ORDER BY p.id;
            ";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Proverbs.Add(new ProverbView
                {
                    Id = reader.GetInt32(0),
                    Reference = reader.GetString(1),
                    Text = reader.GetString(2),
                    Categories = reader.IsDBNull(3) ? "" : reader.GetString(3)
                });
            }
        }

        public static void UpdateProverb(ProverbView p)
        {
            using var conn = new SqliteConnection(ConnStr);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        UPDATE Proverbs
        SET Reference = $ref,
            Text = $text,
            Categories = $cat
        WHERE Id = $id;
    ";

            cmd.Parameters.AddWithValue("$ref", p.Reference);
            cmd.Parameters.AddWithValue("$text", p.Text);
            cmd.Parameters.AddWithValue("$cat", p.Categories);
            cmd.Parameters.AddWithValue("$id", p.Id);

            cmd.ExecuteNonQuery();
        }

        private void CategoryFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CategoryFilterBox.SelectedItem is string selected)
            {
                if (selected == "All")
                {
                    LoadProverbs();
                }
                else
                {
                    LoadProverbsByCategory(selected);
                }
            }
        }

        private void AddProverb_Click(object sender, RoutedEventArgs e)
        {
            var win = new AddProverbWindow();
            if (win.ShowDialog() == true)
            {
                LoadProverbs();
            }
        }

        private void ProverbsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ProverbsGrid.SelectedItem is ProverbView selected)
            {
                var editWindow = new AddProverbWindow(selected);
                if (editWindow.ShowDialog() == true)
                {
                    LoadProverbs();
                }
            }
        }

        private void EditProverb_Click(object sender, RoutedEventArgs e)
        {
            if (ProverbsGrid.SelectedItem is ProverbView selected)
            {
                var editWindow = new AddProverbWindow(selected);
                if (editWindow.ShowDialog() == true)
                {
                    LoadProverbs(); // refresh grid
                }
            }
            else
            {
                MessageBox.Show("Please select a proverb to edit.");
            }
        }
    }
    public class ProverbView
    {
        public int Id { get; set; }
        public required string Reference { get; set; }
        public required string Text { get; set; }
        public required string Categories { get; set; }
    }
    public static class SqliteExtensions
    {
        public static void Execute(this SqliteConnection conn, string sql)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }
    }
}
