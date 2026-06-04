using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace MebelOrg
{
    public partial class WorkWindow : Window
    {
        string connectionString = System.Configuration.ConfigurationManager.ConnectionStrings["FurnitureStore"].ConnectionString;
        string currentTableName = "";
        bool isGuest;
        DataTable currentDataTable = new DataTable();

        public WorkWindow(bool isGuestMode)
        {
            InitializeComponent();
            isGuest = isGuestMode;

            if (isGuest)
            {
                btnAdd.Visibility = Visibility.Collapsed;
                btnEdit.Visibility = Visibility.Collapsed;
                btnDelete.Visibility = Visibility.Collapsed;
            }

            LoadTable("Товары");
        }


        void LoadTable(string tableName)
        {
            try
            {
                currentTableName = tableName;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = $"SELECT * FROM {tableName}";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    currentDataTable = new DataTable();
                    adapter.Fill(currentDataTable);

                    dgvData.ItemsSource = currentDataTable.DefaultView;
                    Title = $"ООО «МебельОрг» - {tableName} (записей: {currentDataTable.Rows.Count})";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке {tableName}:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnProducts_Click(object sender, RoutedEventArgs e) => LoadTable("Товары");
        private void BtnOrders_Click(object sender, RoutedEventArgs e) => LoadTable("Заказы");
        private void BtnUsers_Click(object sender, RoutedEventArgs e) => LoadTable("Пользователи");
        private void BtnPickup_Click(object sender, RoutedEventArgs e) => LoadTable("ПунктыВыдачи");
        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => LoadTable(currentTableName);

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (isGuest) { MessageBox.Show("Гостям недоступно"); return; }

            var newRow = currentDataTable.NewRow();
            var editWindow = new EditWindow(currentDataTable, currentTableName, null);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true)
            {
                LoadTable(currentTableName);
                MessageBox.Show("Запись успешно добавлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (isGuest) { MessageBox.Show("Гостям недоступно"); return; }

            if (dgvData.SelectedItem == null)
            {
                MessageBox.Show("Пожалуйста, выберите запись для редактирования", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView selectedRow = (DataRowView)dgvData.SelectedItem;
            DataRow editingRow = selectedRow.Row;

            var editWindow = new EditWindow(currentDataTable, currentTableName, editingRow);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true)
            {
                LoadTable(currentTableName);
                MessageBox.Show("Запись успешно обновлена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

  
        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (isGuest) { MessageBox.Show("Гостям недоступно"); return; }

            if (dgvData.SelectedItem == null)
            {
                MessageBox.Show("Пожалуйста, выберите запись для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show("Вы уверены, что хотите удалить эту запись?\nЭто действие нельзя отменить!",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    DataRowView selectedRow = (DataRowView)dgvData.SelectedItem;
                    DataRow deletingRow = selectedRow.Row;

                    string primaryKeyColumn = currentDataTable.Columns[0].ColumnName;
                    object idValue = deletingRow[primaryKeyColumn];

                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        if (currentTableName == "ПунктыВыдачи")
                        {
                            string checkQuery = "SELECT COUNT(*) FROM Заказы WHERE Адрес_пункта_выдачи = @id";
                            using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                            {
                                checkCmd.Parameters.AddWithValue("@id", idValue);
                                int count = (int)checkCmd.ExecuteScalar();
                                if (count > 0)
                                {
                                    MessageBox.Show($"Нельзя удалить этот пункт выдачи, так как к нему привязано {count} заказов.\nСначала удалите или измените заказы.",
                                        "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }
                            }
                        }
                        else if (currentTableName == "Товары")
                        {
                            string checkQuery = "SELECT COUNT(*) FROM СоставЗаказа WHERE Артикул_товара = @id";
                            using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                            {
                                checkCmd.Parameters.AddWithValue("@id", idValue);
                                int count = (int)checkCmd.ExecuteScalar();
                                if (count > 0)
                                {
                                    MessageBox.Show($"Нельзя удалить этот товар, так как он присутствует в {count} заказах.\nСначала удалите заказы с этим товаром.",
                                        "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }
                            }
                        }

                        string query = $"DELETE FROM {currentTableName} WHERE {primaryKeyColumn} = @id";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@id", idValue);
                            int rowsAffected = cmd.ExecuteNonQuery();

                            if (rowsAffected > 0)
                            {
                                LoadTable(currentTableName);
                                MessageBox.Show("Запись успешно удалена!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                            else
                            {
                                MessageBox.Show("Не удалось удалить запись", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }


            }
        }
    }
}