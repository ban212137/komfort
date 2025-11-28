using System;
using System.Data;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace komfort
{
    public static class DataAccess
    {
        public const string ConnectionString =
            @"Data Source=ADCLG1;Initial Catalog=ProductionDB;Integrated Security=true;TrustServerCertificate=true;";

        public static DataTable ExecuteQuery(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            using (var conn = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                var da = new SqlDataAdapter(cmd);
                da.Fill(dt);
            }
            return dt;
        }

        public static int ExecuteNonQuery(string sql, params SqlParameter[] parameters)
        {
            using (var conn = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public static T ExecuteScalar<T>(string sql, params SqlParameter[] parameters)
        {
            using (var conn = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null && parameters.Length > 0)
                    cmd.Parameters.AddRange(parameters);

                conn.Open();
                var result = cmd.ExecuteScalar();
                return result == DBNull.Value ? default(T) : (T)Convert.ChangeType(result, typeof(T));
            }
        }


        public static void TestConnection()
        {
            try
            {
                using (var conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    MessageBox.Show("Подключение к БД успешно!", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    var tables = ExecuteQuery(@"
                        SELECT TABLE_NAME 
                        FROM INFORMATION_SCHEMA.TABLES 
                        WHERE TABLE_TYPE = 'BASE TABLE'");

                    string tableList = "Таблицы в БД:\n";
                    foreach (DataRow row in tables.Rows)
                        tableList += $"- {row[0]}\n";

                    MessageBox.Show(tableList, "Таблицы", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static DataTable GetWorkshopsForProduct(string productName)
        {
            string sql = @"
                SELECT 
                    ц.Название_цеха AS [Название цеха],
                    ц.Тип_цеха AS [Тип цеха],
                    ц.Количество_человек_для_производства AS [Количество человек],
                    цп.Время_изготовления_ч AS [Время, ч],
                    цп.Количество AS [Количество]
                FROM Цеха_продукты цп
                INNER JOIN Цеха ц ON цп.Название_цеха = ц.Название_цеха
                WHERE цп.Наименование_продукции = @productName";

            return ExecuteQuery(sql, new SqlParameter("@productName", productName));
        }

        public static decimal GetProductTypeCoefficient(string productType)
        {
            string sql = "SELECT Коэффициент_типа_продукции FROM Тип_продукта WHERE Тип_продукции = @type";
            return ExecuteScalar<decimal>(sql, new SqlParameter("@type", productType));
        }

        public static decimal GetMaterialLossPercent(string materialType)
        {
            string sql = "SELECT Процент_потерь_сырья FROM Тип_материала WHERE Тип_материала = @type";
            return ExecuteScalar<decimal>(sql, new SqlParameter("@type", materialType));
        }


        /// <summary>
        /// Получить все продукты
        /// </summary>
        public static DataTable GetAllProducts()
        {
            string sql = @"
                SELECT 
                    п.Наименование_продукции AS [Наименование],
                    п.Артикул,
                    п.Тип_продукции AS [Тип],
                    п.Минимальная_стоимость_для_партнера AS [Мин. стоимость],
                    п.Основной_материал AS [Материал],
                    п.Поставщик,
                    п.Создатель
                FROM Продукты п";
            return ExecuteQuery(sql);
        }

        /// <summary>
        /// Получить продукт по наименованию
        /// </summary>
        public static DataRow GetProductByName(string productName)
        {
            string sql = "SELECT * FROM Продукты WHERE Наименование_продукции = @name";
            var dt = ExecuteQuery(sql, new SqlParameter("@name", productName));
            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        /// <summary>
        /// Проверить существование продукта
        /// </summary>
        public static bool ProductExists(string productName)
        {
            string sql = "SELECT COUNT(*) FROM Продукты WHERE Наименование_продукции = @name";
            return ExecuteScalar<int>(sql, new SqlParameter("@name", productName)) > 0;
        }

        /// <summary>
        /// Получить все типы продукции
        /// </summary>
        public static DataTable GetAllProductTypes()
        {
            string sql = "SELECT Тип_продукции AS [Тип], Коэффициент_типа_продукции AS [Коэффициент] FROM Тип_продукта";
            return ExecuteQuery(sql);
        }

        /// <summary>
        /// Получить все типы материалов
        /// </summary>
        public static DataTable GetAllMaterialTypes()
        {
            string sql = "SELECT Тип_материала AS [Тип], Процент_потерь_сырья AS [Процент потерь, %] FROM Тип_материала";
            return ExecuteQuery(sql);
        }

        /// <summary>
        /// Получить все цеха
        /// </summary>
        public static DataTable GetAllWorkshops()
        {
            string sql = @"
                SELECT 
                    Название_цеха AS [Название],
                    Тип_цеха AS [Тип],
                    Количество_человек_для_производства AS [Количество человек]
                FROM Цеха";
            return ExecuteQuery(sql);
        }

        /// <summary>
        /// Проверить авторизацию пользователя
        /// </summary>
        public static DataRow AuthenticateUser(string login, string password)
        {
            string sql = @"
                SELECT Логин, Роль_сотрудника AS [Роль], ФИО 
                FROM Пользователи 
                WHERE Логин = @login AND Пароль = @password";

            var dt = ExecuteQuery(sql,
                new SqlParameter("@login", login),
                new SqlParameter("@password", password));

            return dt.Rows.Count > 0 ? dt.Rows[0] : null;
        }

        /// <summary>
        /// Добавить новый продукт
        /// </summary>
        public static void AddProduct(string name, string type, string article, decimal minCost,
            string material, string creator, string supplier = null)
        {
            string sql = @"
                INSERT INTO Продукты 
                (Наименование_продукции, Тип_продукции, Артикул, Минимальная_стоимость_для_партнера, 
                 Основной_материал, Создатель, Поставщик)
                VALUES (@name, @type, @article, @minCost, @material, @creator, @supplier)";

            ExecuteNonQuery(sql,
                new SqlParameter("@name", name),
                new SqlParameter("@type", type),
                new SqlParameter("@article", article),
                new SqlParameter("@minCost", minCost),
                new SqlParameter("@material", material),
                new SqlParameter("@creator", creator),
                new SqlParameter("@supplier", (object)supplier ?? DBNull.Value));
        }

        /// <summary>
        /// Добавить связь продукта с цехом
        /// </summary>
        public static void AddProductWorkshop(string productName, string workshopName, decimal hours, int quantity)
        {
            string sql = @"
                INSERT INTO Цеха_продукты 
                (Наименование_продукции, Название_цеха, Время_изготовления_ч, Количество)
                VALUES (@productName, @workshopName, @hours, @quantity)";

            ExecuteNonQuery(sql,
                new SqlParameter("@productName", productName),
                new SqlParameter("@workshopName", workshopName),
                new SqlParameter("@hours", hours),
                new SqlParameter("@quantity", quantity));
        }

        /// <summary>
        /// Удалить продукт (каскадно удалятся связи с цехами)
        /// </summary>
        public static void DeleteProduct(string productName)
        {
            string sql = "DELETE FROM Продукты WHERE Наименование_продукции = @name";
            ExecuteNonQuery(sql, new SqlParameter("@name", productName));
        }
    }
}
