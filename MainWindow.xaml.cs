using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using OzonWarehouseApp.Data;
using OzonWarehouseApp.Models;

namespace OzonWarehouseApp
{
    public partial class MainWindow : Window
    {
        private List<Warehouse> _allWarehouses = new List<Warehouse>();
        private List<Product> _allProducts = new List<Product>();
        private List<Order> _allOrders = new List<Order>();

        public MainWindow()
        {
            InitializeComponent();
            try
            {
                Database.Initialize();
                LoadAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка инициализации базы: " + ex.Message);
            }
        }

        private void LoadAll()
        {
            _allWarehouses = Database.GetWarehouses();
            _allProducts = Database.GetProducts();
            _allOrders = Database.GetOrders();

            GridWarehouses.ItemsSource = _allWarehouses;
            GridProducts.ItemsSource = _allProducts;
            GridOrders.ItemsSource = _allOrders;

            RefreshDashboard();
            ApplyWarehouseFilter();
            ApplyProductFilter();
            ApplyOrderFilter();

            if (CmbNewOrderStatus.Items.Count == 0)
            {
                CmbNewOrderStatus.Items.Add("Новый");
                CmbNewOrderStatus.Items.Add("В сборке");
                CmbNewOrderStatus.Items.Add("Отправлен");
                CmbNewOrderStatus.Items.Add("Доставлен");
                CmbNewOrderStatus.Items.Add("Отменён");
                CmbNewOrderStatus.SelectedIndex = 0;
            }

            CmbOrderProduct.ItemsSource = Database.GetProducts();
            CmbOrderProduct.DisplayMemberPath = "Name";
            CmbOrderProduct.SelectedValuePath = "Id";

            TxtLog.Text = "Данные загружены: складов " + _allWarehouses.Count +
                          ", товаров " + _allProducts.Count +
                          ", заказов " + _allOrders.Count;
        }

        private void RefreshDashboard()
        {
            List<WarehouseSummary> summaries = Database.GetWarehouseSummaries();
            GridSummary.ItemsSource = summaries;

            StatWarehouses.Text = _allWarehouses.Count.ToString();
            int active = 0;
            foreach (var w in _allWarehouses)
            {
                if (w.IsActive) active++;
            }
            StatWarehousesActive.Text = "активных " + active;

            StatProducts.Text = _allProducts.Count.ToString();

            int totalUnits = 0;
            int totalReserved = 0;
            List<Stock> stocks = Database.GetStocks();
            foreach (var s in stocks)
            {
                totalUnits += s.Quantity;
                totalReserved += s.Reserved;
            }
            StatUnits.Text = totalUnits.ToString();
            StatReserved.Text = "в резерве " + totalReserved;

            decimal value = Database.GetTotalInventoryValue();
            StatValue.Text = value.ToString("N0") + " ₽";
        }

        private void ApplyWarehouseFilter()
        {
            string query = (TxtSearchWarehouse.Text ?? "").Trim().ToLower();
            if (query.Length == 0)
            {
                GridWarehouses.ItemsSource = _allWarehouses;
                return;
            }
            var filtered = new List<Warehouse>();
            foreach (var w in _allWarehouses)
            {
                string name = (w.Name ?? "").ToLower();
                string addr = (w.Address ?? "").ToLower();
                if (name.Contains(query) || addr.Contains(query))
                    filtered.Add(w);
            }
            GridWarehouses.ItemsSource = filtered;
        }

        private void ApplyProductFilter()
        {
            string query = (TxtSearchProduct.Text ?? "").Trim().ToLower();
            if (query.Length == 0)
            {
                GridProducts.ItemsSource = _allProducts;
                return;
            }
            var filtered = new List<Product>();
            foreach (var p in _allProducts)
            {
                string name = (p.Name ?? "").ToLower();
                string offer = (p.OfferId ?? "").ToLower();
                if (name.Contains(query) || offer.Contains(query))
                    filtered.Add(p);
            }
            GridProducts.ItemsSource = filtered;
        }

        private void ApplyOrderFilter()
        {
            string query = (TxtSearchOrder.Text ?? "").Trim().ToLower();
            if (query.Length == 0)
            {
                GridOrders.ItemsSource = _allOrders;
                return;
            }
            var filtered = new List<Order>();
            foreach (var o in _allOrders)
            {
                string num = (o.OrderNumber ?? "").ToLower();
                string status = (o.Status ?? "").ToLower();
                if (num.Contains(query) || status.Contains(query))
                    filtered.Add(o);
            }
            GridOrders.ItemsSource = filtered;
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadAll();
            TxtLog.Text = "Данные обновлены";
        }

        private void TxtSearchWarehouse_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyWarehouseFilter();
        }

        private void TxtSearchProduct_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyProductFilter();
        }

        private void TxtSearchOrder_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyOrderFilter();
        }

        // ===== СКЛАДЫ =====

        private void BtnAddWarehouse_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNewWarehouseName.Text))
            {
                TxtLog.Text = "Введите название склада";
                return;
            }
            Database.AddWarehouse(TxtNewWarehouseName.Text.Trim(),
                                  TxtNewWarehouseAddress.Text.Trim(), true);
            TxtNewWarehouseName.Clear();
            TxtNewWarehouseAddress.Clear();
            LoadAll();
            TxtLog.Text = "Склад добавлен";
        }

        private void BtnDeleteWarehouse_Click(object sender, RoutedEventArgs e)
        {
            Warehouse w = GridWarehouses.SelectedItem as Warehouse;
            if (w == null)
            {
                TxtLog.Text = "Выберите склад в таблице";
                return;
            }
            MessageBoxResult ok = MessageBox.Show(
                "Удалить склад «" + w.Name + "» и все его остатки?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (ok != MessageBoxResult.Yes) return;

            Database.DeleteWarehouse(w.Id);
            LoadAll();
            TxtLog.Text = "Склад «" + w.Name + "» удалён";
        }

        // ===== ТОВАРЫ =====

        private void BtnAddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNewOfferId.Text) ||
                string.IsNullOrWhiteSpace(TxtNewProductName.Text))
            {
                TxtLog.Text = "Введите артикул и название";
                return;
            }

            decimal price;
            if (!decimal.TryParse(TxtNewPrice.Text, out price)) price = 0;

            try
            {
                Database.AddProduct(TxtNewOfferId.Text.Trim(),
                                    TxtNewProductName.Text.Trim(), price);
                TxtNewOfferId.Clear();
                TxtNewProductName.Clear();
                TxtNewPrice.Clear();
                LoadAll();
                TxtLog.Text = "Товар добавлен";
            }
            catch (Exception ex)
            {
                TxtLog.Text = "Ошибка: " + ex.Message;
            }
        }

        private void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            Product p = GridProducts.SelectedItem as Product;
            if (p == null)
            {
                TxtLog.Text = "Выберите товар в таблице";
                return;
            }
            MessageBoxResult ok = MessageBox.Show(
                "Удалить товар «" + p.Name + "» и все его остатки?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (ok != MessageBoxResult.Yes) return;

            Database.DeleteProduct(p.Id);
            LoadAll();
            TxtLog.Text = "Товар «" + p.Name + "» удалён";
        }

        // ===== ЗАКАЗЫ =====

        private void BtnAddOrder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNewOrderNumber.Text) ||
                string.IsNullOrWhiteSpace(TxtNewOrderDate.Text))
            {
                TxtLog.Text = "Введите номер и дату заказа";
                return;
            }
            if (CmbOrderProduct.SelectedValue == null)
            {
                TxtLog.Text = "Выберите товар";
                return;
            }
            int qty;
            if (!int.TryParse(TxtOrderQty.Text, out qty) || qty <= 0)
            {
                TxtLog.Text = "Введите корректное количество";
                return;
            }
            long pid = Convert.ToInt64(CmbOrderProduct.SelectedValue);
            string status = CmbNewOrderStatus.SelectedItem != null
                ? CmbNewOrderStatus.SelectedItem.ToString() : "Новый";

            try
            {
                Database.AddOrder(TxtNewOrderNumber.Text.Trim(),
                                  TxtNewOrderDate.Text.Trim(),
                                  status, pid, qty);
                TxtNewOrderNumber.Clear();
                TxtNewOrderDate.Clear();
                TxtOrderQty.Clear();
                LoadAll();
                TxtLog.Text = "Заказ добавлен";
            }
            catch (Exception ex)
            {
                TxtLog.Text = "Ошибка: " + ex.Message;
            }
        }

        private void BtnChangeOrderStatus_Click(object sender, RoutedEventArgs e)
        {
            Order o = GridOrders.SelectedItem as Order;
            if (o == null)
            {
                TxtLog.Text = "Выберите заказ в таблице";
                return;
            }
            if (CmbNewOrderStatus.SelectedItem == null)
            {
                TxtLog.Text = "Выберите статус в выпадающем списке";
                return;
            }

            string newStatus = CmbNewOrderStatus.SelectedItem.ToString();
            Database.UpdateOrderStatus(o.Id, newStatus);
            LoadAll();
            TxtLog.Text = "Статус заказа " + o.OrderNumber + " изменён на " + newStatus;
        }

        private void BtnDeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            Order o = GridOrders.SelectedItem as Order;
            if (o == null)
            {
                TxtLog.Text = "Выберите заказ в таблице";
                return;
            }
            MessageBoxResult ok = MessageBox.Show(
                "Удалить заказ «" + o.OrderNumber + "» и все его позиции?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (ok != MessageBoxResult.Yes) return;

            Database.DeleteOrder(o.Id);
            LoadAll();
            TxtLog.Text = "Заказ «" + o.OrderNumber + "» удалён";
        }

        // ===== ЭКСПОРТ CSV =====

        private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string file = "ozon_export_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv";
                var sb = new StringBuilder();

                sb.AppendLine("=== СКЛАДЫ ===");
                sb.AppendLine("ID;Название;Адрес;Активен");
                foreach (var w in _allWarehouses)
                {
                    sb.AppendLine(w.Id + ";" + w.Name + ";" + w.Address + ";" +
                                  (w.IsActive ? "да" : "нет"));
                }

                sb.AppendLine();
                sb.AppendLine("=== ТОВАРЫ ===");
                sb.AppendLine("ID;Артикул;Название;Цена");
                foreach (var p in _allProducts)
                {
                    sb.AppendLine(p.Id + ";" + p.OfferId + ";" + p.Name + ";" + p.Price);
                }

                sb.AppendLine();
                sb.AppendLine("=== ЗАКАЗЫ ===");
                sb.AppendLine("ID;Номер;Дата;Статус;Сумма;Состав");
                foreach (var o in _allOrders)
                {
                    sb.AppendLine(o.Id + ";" + o.OrderNumber + ";" + o.OrderDate + ";" +
                                  o.Status + ";" + o.Total + ";" + o.ItemsSummary);
                }

                sb.AppendLine();
                sb.AppendLine("=== СВОДКА ПО СКЛАДАМ ===");
                sb.AppendLine("Склад;Товаров;Единиц;Стоимость");
                List<WarehouseSummary> summaries = Database.GetWarehouseSummaries();
                foreach (var s in summaries)
                {
                    sb.AppendLine(s.WarehouseName + ";" + s.ProductCount + ";" +
                                  s.TotalQuantity + ";" + s.TotalValue);
                }

                File.WriteAllText(file, sb.ToString(), new UTF8Encoding(true));
                TxtLog.Text = "Экспорт сохранён: " + file;
            }
            catch (Exception ex)
            {
                TxtLog.Text = "Ошибка экспорта: " + ex.Message;
            }
        }
    }
}