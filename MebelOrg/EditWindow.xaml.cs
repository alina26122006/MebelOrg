using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace MebelOrg
{
    public partial class EditWindow : Window
    {
        string connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["FurnitureStore"].ConnectionString;
        DataTable tableSchema;
        string tableName;
        DataRow editingRow;
        bool isEdit = false;
        string primaryKeyColumn;
        object primaryKeyValue;

        public EditWindow(DataTable schema, string name, DataRow row)
        {
            InitializeComponent();
            tableSchema = schema;
            tableName = name;
            editingRow = row;
            isEdit = (row != null);

            // Определяем первичный ключ (первый столбец)
            primaryKeyColumn = tableSchema.Columns[0].ColumnName;
            if (isEdit)
                primaryKeyValue = editingRow[primaryKeyColumn];

            BuildForm();

            if (isEdit)
                this.Title = $"Редактирование - {tableName}";
            else
                this.Title = $"Добавление - {tableName}";
        }

        void BuildForm()
        {
            spFields.Children.Clear();

            for (int i = 0; i < tableSchema.Columns.Count; i++)
            {
                var column = tableSchema.Columns[i];

                // Пропускаем автоинкрементные поля (ID)
                if (column.AutoIncrement)
                    continue;

                var stackPanel = new StackPanel { Margin = new Thickness(0, 5, 0, 5) };

                var label = new TextBlock
                {
                    Text = column.ColumnName,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 3),
                    FontSize = 12
                };

                TextBox textBox = new TextBox
                {
                    Name = $"txt_{column.ColumnName}",
                    Tag = column.ColumnName,
                    Margin = new Thickness(0, 0, 0, 0),
                    Height = 25
                };

                // Заполняем значение если редактируем
                if (isEdit && editingRow[column.ColumnName] != DBNull.Value)
                {
                    textBox.Text = editingRow[column.ColumnName].ToString();
                }

                // Для дат можно добавить подсказку
                if (column.DataType == typeof(DateTime))
                {
                    textBox.ToolTip = "Формат: ГГГГ-ММ-ДД";
                    if (!isEdit)
                        textBox.Text = DateTime.Now.ToString("yyyy-MM-dd");
                }

                stackPanel.Children.Add(label);
                stackPanel.Children.Add(textBox);
                spFields.Children.Add(stackPanel);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    if (!isEdit) // INSERT
                    {
                        string columns = "";
                        string values = "";

                        foreach (var child in spFields.Children)
                        {
                            if (child is StackPanel stack && stack.Children[1] is TextBox tb)
                            {
                                columns += $"[{tb.Tag}], ";
                                values += $"@{tb.Tag}, ";
                            }
                        }

                        columns = columns.TrimEnd(',', ' ');
                        values = values.TrimEnd(',', ' ');
                        string query = $"INSERT INTO {tableName} ({columns}) VALUES ({values})";

                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            foreach (var child in spFields.Children)
                            {
                                if (child is StackPanel stack && stack.Children[1] is TextBox tb)
                                {
                                    string value = string.IsNullOrEmpty(tb.Text) ? "" : tb.Text;
                                    cmd.Parameters.AddWithValue($"@{tb.Tag}", value);
                                }
                            }
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else // UPDATE
                    {
                        string setClause = "";

                        foreach (var child in spFields.Children)
                        {
                            if (child is StackPanel stack && stack.Children[1] is TextBox tb)
                            {
                                if (tb.Tag.ToString() != primaryKeyColumn)
                                {
                                    setClause += $"[{tb.Tag}] = @{tb.Tag}, ";
                                }
                            }
                        }

                        setClause = setClause.TrimEnd(',', ' ');
                        string query = $"UPDATE {tableName} SET {setClause} WHERE [{primaryKeyColumn}] = @id";

                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            foreach (var child in spFields.Children)
                            {
                                if (child is StackPanel stack && stack.Children[1] is TextBox tb)
                                {
                                    if (tb.Tag.ToString() != primaryKeyColumn)
                                    {
                                        string value = string.IsNullOrEmpty(tb.Text) ? "" : tb.Text;
                                        cmd.Parameters.AddWithValue($"@{tb.Tag}", value);
                                    }
                                }
                            }
                            cmd.Parameters.AddWithValue("@id", primaryKeyValue);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении:\n{ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}