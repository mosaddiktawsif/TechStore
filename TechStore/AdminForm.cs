using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySqlConnector;

namespace TechStore
{
    /// <summary>Main admin window: Dashboard, Products, Customers, Sales. UI is built in code.</summary>
    public class AdminForm : Form
    {
        private readonly Form loginForm;
        private bool loggingOut = false;
        private bool binding = false;

        private TabControl tabs;

        // Dashboard
        private Label lblProducts, lblCustomers, lblOrders, lblRevenue, lblLow;

        // Products
        private DataGridView gridProducts;
        private TextBox txtPName, txtPCategory, txtPPrice, txtPStock, txtSearch;
        private ComboBox cmbPSupplier;
        private int selectedProductId = 0;

        // Customers
        private DataGridView gridCustomers;
        private TextBox txtFirst, txtLast, txtEmail, txtPhone, txtAddress;
        private int selectedCustomerId = 0;

        // Sales
        private ComboBox cmbCustomer, cmbProduct;
        private NumericUpDown numQty;
        private DataGridView gridCart, gridOrders;
        private Label lblTotal;
        private DataTable cart;

        public AdminForm(Form login)
        {
            loginForm = login;

            Text = "Tech Store LTD - Admin";
            Size = new Size(1100, 650);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.SandyBrown;
            FormClosed += (s, e) => { if (!loggingOut) Application.Exit(); };

            tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10F) };
            tabs.TabPages.Add(BuildDashboardTab());
            tabs.TabPages.Add(BuildProductsTab());
            tabs.TabPages.Add(BuildCustomersTab());
            tabs.TabPages.Add(BuildSalesTab());
            tabs.SelectedIndexChanged += (s, e) => RefreshAll();

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 40 };
            var btnLogout = new Button { Text = "Logout", Width = 100, Dock = DockStyle.Right };
            btnLogout.Click += (s, e) =>
            {
                loggingOut = true;
                loginForm.Show();
                Close();
            };
            bottom.Controls.Add(btnLogout);

            Controls.Add(tabs);
            Controls.Add(bottom);

            Load += (s, e) => RefreshAll();
        }

        // ---------- helpers ----------
        private void SafeRun(Action a)
        {
            try { a(); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Database error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshAll()
        {
            SafeRun(() =>
            {
                LoadDashboard();
                LoadSuppliers();
                LoadProducts();
                LoadCustomers();
                LoadSalesLookups();
                LoadOrders();
            });
        }

        private static Label MakeLabel(string text, int x, int y)
        {
            return new Label { Text = text, Left = x, Top = y, AutoSize = true };
        }

        private static TextBox MakeBox(int x, int y, int w)
        {
            return new TextBox { Left = x, Top = y, Width = w };
        }

        private static DataGridView MakeGrid()
        {
            return new DataGridView
            {
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                RowHeadersVisible = false
            };
        }

        private static MySqlParameter P(string name, object value)
        {
            return new MySqlParameter(name, value);
        }

        // ---------- Dashboard ----------
        private TabPage BuildDashboardTab()
        {
            var page = new TabPage("Dashboard");
            lblProducts = MakeStat(page, "Products", 30, 30);
            lblCustomers = MakeStat(page, "Customers", 290, 30);
            lblOrders = MakeStat(page, "Orders", 550, 30);
            lblRevenue = MakeStat(page, "Revenue", 30, 160);
            lblLow = MakeStat(page, "Low stock items", 290, 160);
            return page;
        }

        private Label MakeStat(TabPage page, string title, int x, int y)
        {
            var box = new Panel { Left = x, Top = y, Width = 240, Height = 110, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.WhiteSmoke };
            box.Controls.Add(new Label { Text = title, Left = 10, Top = 10, AutoSize = true, Font = new Font("Segoe UI", 11F) });
            var value = new Label { Text = "0", Left = 10, Top = 45, AutoSize = true, Font = new Font("Segoe UI", 24F, FontStyle.Bold) };
            box.Controls.Add(value);
            page.Controls.Add(box);
            return value;
        }

        private void LoadDashboard()
        {
            lblProducts.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM Products"));
            lblCustomers.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM Customers"));
            lblOrders.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM Orders"));
            lblRevenue.Text = Convert.ToDecimal(Db.Scalar("SELECT IFNULL(SUM(TotalAmount),0) FROM Orders")).ToString("N2");
            lblLow.Text = Convert.ToString(Db.Scalar("SELECT COUNT(*) FROM Inventory WHERE CurrentStock <= ReorderLevel"));
        }

        // ---------- Products ----------
        private TabPage BuildProductsTab()
        {
            var page = new TabPage("Products");
            gridProducts = MakeGrid();
            gridProducts.SetBounds(10, 150, 1050, 380);
            gridProducts.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            gridProducts.SelectionChanged += (s, e) => PickProduct();

            page.Controls.Add(MakeLabel("Name", 10, 15));          txtPName = MakeBox(10, 38, 180);
            page.Controls.Add(MakeLabel("Category", 200, 15));     txtPCategory = MakeBox(200, 38, 140);
            page.Controls.Add(MakeLabel("Price", 350, 15));        txtPPrice = MakeBox(350, 38, 90);
            page.Controls.Add(MakeLabel("Stock", 450, 15));        txtPStock = MakeBox(450, 38, 80);
            page.Controls.Add(MakeLabel("Supplier", 540, 15));
            cmbPSupplier = new ComboBox { Left = 540, Top = 38, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            page.Controls.AddRange(new Control[] { txtPName, txtPCategory, txtPPrice, txtPStock, cmbPSupplier });

            var btnAdd = new Button { Text = "Add", Left = 10, Top = 75, Width = 90 };
            var btnUpdate = new Button { Text = "Update", Left = 110, Top = 75, Width = 90 };
            var btnDelete = new Button { Text = "Delete", Left = 210, Top = 75, Width = 90 };
            var btnClear = new Button { Text = "Clear", Left = 310, Top = 75, Width = 90 };
            btnAdd.Click += (s, e) => SafeRun(AddProduct);
            btnUpdate.Click += (s, e) => SafeRun(UpdateProduct);
            btnDelete.Click += (s, e) => SafeRun(DeleteProduct);
            btnClear.Click += (s, e) => ClearProductForm();

            page.Controls.Add(MakeLabel("Search", 450, 80));
            txtSearch = MakeBox(510, 77, 200);
            txtSearch.TextChanged += (s, e) => SafeRun(LoadProducts);

            page.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear, txtSearch, gridProducts });
            return page;
        }

        private void LoadSuppliers()
        {
            object keep = cmbPSupplier.SelectedValue;
            var dt = Db.Query("SELECT SupplierID, Name FROM Suppliers ORDER BY Name");
            cmbPSupplier.DisplayMember = "Name";
            cmbPSupplier.ValueMember = "SupplierID";
            cmbPSupplier.DataSource = dt;
            if (keep != null && !(keep is DataRowView)) cmbPSupplier.SelectedValue = keep;
        }

        private void LoadProducts()
        {
            string like = "%" + (txtSearch == null ? "" : txtSearch.Text.Trim()) + "%";
            binding = true;
            try
            {
                gridProducts.DataSource = Db.Query(
                    @"SELECT ProductID, Name, Category, Price, StockQuantity, SupplierID
                      FROM Products WHERE Name LIKE @q OR Category LIKE @q ORDER BY ProductID",
                    P("@q", like));
                gridProducts.ClearSelection();
            }
            finally { binding = false; }
        }

        private void PickProduct()
        {
            if (binding || gridProducts.CurrentRow == null || !gridProducts.CurrentRow.Selected) return;
            var r = gridProducts.CurrentRow;
            selectedProductId = Convert.ToInt32(r.Cells["ProductID"].Value);
            txtPName.Text = Convert.ToString(r.Cells["Name"].Value);
            txtPCategory.Text = Convert.ToString(r.Cells["Category"].Value);
            txtPPrice.Text = Convert.ToString(r.Cells["Price"].Value);
            txtPStock.Text = Convert.ToString(r.Cells["StockQuantity"].Value);
            cmbPSupplier.SelectedValue = Convert.ToInt32(r.Cells["SupplierID"].Value);
        }

        private void ClearProductForm()
        {
            selectedProductId = 0;
            txtPName.Clear(); txtPCategory.Clear(); txtPPrice.Clear(); txtPStock.Clear();
            if (cmbPSupplier.Items.Count > 0) cmbPSupplier.SelectedIndex = 0;
            gridProducts.ClearSelection();
        }

        private bool ReadProductForm(out decimal price, out int stock, out int supplier)
        {
            price = 0; stock = 0; supplier = 0;
            if (txtPName.Text.Trim() == "" || txtPCategory.Text.Trim() == "" ||
                !decimal.TryParse(txtPPrice.Text, out price) || price < 0 ||
                !int.TryParse(txtPStock.Text, out stock) || stock < 0 ||
                cmbPSupplier.SelectedValue == null)
            {
                MessageBox.Show("Please fill all product fields with valid values.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            supplier = Convert.ToInt32(cmbPSupplier.SelectedValue);
            return true;
        }

        private void AddProduct()
        {
            decimal price; int stock, supplier;
            if (!ReadProductForm(out price, out stock, out supplier)) return;

            string name = txtPName.Text.Trim();
            string category = txtPCategory.Text.Trim();

            Db.InTransaction((con, tx) =>
            {
                var cmd = new MySqlCommand(
                    @"INSERT INTO Products (Name, Category, Price, StockQuantity, SupplierID)
                      VALUES (@n,@c,@p,@s,@sup)", con, tx);
                cmd.Parameters.AddWithValue("@n", name);
                cmd.Parameters.AddWithValue("@c", category);
                cmd.Parameters.AddWithValue("@p", price);
                cmd.Parameters.AddWithValue("@s", stock);
                cmd.Parameters.AddWithValue("@sup", supplier);
                cmd.ExecuteNonQuery();
                long id = cmd.LastInsertedId;

                var inv = new MySqlCommand(
                    @"INSERT INTO Inventory (ProductID, CurrentStock, ReorderLevel, LastRestocked)
                      VALUES (@id,@s,10,CURDATE())", con, tx);
                inv.Parameters.AddWithValue("@id", id);
                inv.Parameters.AddWithValue("@s", stock);
                inv.ExecuteNonQuery();
            });

            ClearProductForm();
            RefreshAll();
        }

        private void UpdateProduct()
        {
            if (selectedProductId == 0) { MessageBox.Show("Select a product first."); return; }
            decimal price; int stock, supplier;
            if (!ReadProductForm(out price, out stock, out supplier)) return;

            string name = txtPName.Text.Trim();
            string category = txtPCategory.Text.Trim();
            int id = selectedProductId;

            Db.InTransaction((con, tx) =>
            {
                var cmd = new MySqlCommand(
                    @"UPDATE Products SET Name=@n, Category=@c, Price=@p, StockQuantity=@s, SupplierID=@sup
                      WHERE ProductID=@id", con, tx);
                cmd.Parameters.AddWithValue("@n", name);
                cmd.Parameters.AddWithValue("@c", category);
                cmd.Parameters.AddWithValue("@p", price);
                cmd.Parameters.AddWithValue("@s", stock);
                cmd.Parameters.AddWithValue("@sup", supplier);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();

                var inv = new MySqlCommand("UPDATE Inventory SET CurrentStock=@s WHERE ProductID=@id", con, tx);
                inv.Parameters.AddWithValue("@s", stock);
                inv.Parameters.AddWithValue("@id", id);
                inv.ExecuteNonQuery();
            });

            RefreshAll();
        }

        private void DeleteProduct()
        {
            if (selectedProductId == 0) { MessageBox.Show("Select a product first."); return; }
            if (MessageBox.Show("Delete this product?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            long used = Convert.ToInt64(Db.Scalar("SELECT COUNT(*) FROM OrderDetails WHERE ProductID=@id", P("@id", selectedProductId)));
            if (used > 0)
            {
                MessageBox.Show("This product appears in existing orders and cannot be deleted.", "Cannot delete",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Inventory row is removed automatically (ON DELETE CASCADE)
            Db.Execute("DELETE FROM Products WHERE ProductID=@id", P("@id", selectedProductId));
            ClearProductForm();
            RefreshAll();
        }

        // ---------- Customers ----------
        private TabPage BuildCustomersTab()
        {
            var page = new TabPage("Customers");
            gridCustomers = MakeGrid();
            gridCustomers.SetBounds(10, 150, 1050, 380);
            gridCustomers.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            gridCustomers.SelectionChanged += (s, e) => PickCustomer();

            page.Controls.Add(MakeLabel("First name", 10, 15));  txtFirst = MakeBox(10, 38, 130);
            page.Controls.Add(MakeLabel("Last name", 150, 15));  txtLast = MakeBox(150, 38, 130);
            page.Controls.Add(MakeLabel("Email", 290, 15));      txtEmail = MakeBox(290, 38, 200);
            page.Controls.Add(MakeLabel("Phone", 500, 15));      txtPhone = MakeBox(500, 38, 130);
            page.Controls.Add(MakeLabel("Address", 640, 15));    txtAddress = MakeBox(640, 38, 250);
            page.Controls.AddRange(new Control[] { txtFirst, txtLast, txtEmail, txtPhone, txtAddress });

            var btnAdd = new Button { Text = "Add", Left = 10, Top = 75, Width = 90 };
            var btnUpdate = new Button { Text = "Update", Left = 110, Top = 75, Width = 90 };
            var btnDelete = new Button { Text = "Delete", Left = 210, Top = 75, Width = 90 };
            var btnClear = new Button { Text = "Clear", Left = 310, Top = 75, Width = 90 };
            btnAdd.Click += (s, e) => SafeRun(AddCustomer);
            btnUpdate.Click += (s, e) => SafeRun(UpdateCustomer);
            btnDelete.Click += (s, e) => SafeRun(DeleteCustomer);
            btnClear.Click += (s, e) => ClearCustomerForm();
            page.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear, gridCustomers });
            return page;
        }

        private void LoadCustomers()
        {
            binding = true;
            try
            {
                gridCustomers.DataSource = Db.Query(
                    "SELECT CustomerID, FirstName, LastName, Email, Phone, Address, RegistrationDate FROM Customers ORDER BY CustomerID");
                gridCustomers.ClearSelection();
            }
            finally { binding = false; }
        }

        private void PickCustomer()
        {
            if (binding || gridCustomers.CurrentRow == null || !gridCustomers.CurrentRow.Selected) return;
            var r = gridCustomers.CurrentRow;
            selectedCustomerId = Convert.ToInt32(r.Cells["CustomerID"].Value);
            txtFirst.Text = Convert.ToString(r.Cells["FirstName"].Value);
            txtLast.Text = Convert.ToString(r.Cells["LastName"].Value);
            txtEmail.Text = Convert.ToString(r.Cells["Email"].Value);
            txtPhone.Text = Convert.ToString(r.Cells["Phone"].Value);
            txtAddress.Text = Convert.ToString(r.Cells["Address"].Value);
        }

        private void ClearCustomerForm()
        {
            selectedCustomerId = 0;
            txtFirst.Clear(); txtLast.Clear(); txtEmail.Clear(); txtPhone.Clear(); txtAddress.Clear();
            gridCustomers.ClearSelection();
        }

        private bool CustomerFormValid()
        {
            if (txtFirst.Text.Trim() == "" || txtLast.Text.Trim() == "" ||
                txtEmail.Text.Trim() == "" || txtPhone.Text.Trim() == "")
            {
                MessageBox.Show("First name, last name, email and phone are required.", "Validation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private MySqlParameter[] CustomerParams()
        {
            return new[]
            {
                P("@f", txtFirst.Text.Trim()), P("@l", txtLast.Text.Trim()),
                P("@e", txtEmail.Text.Trim()), P("@p", txtPhone.Text.Trim()),
                P("@a", txtAddress.Text.Trim()), P("@id", selectedCustomerId)
            };
        }

        private void AddCustomer()
        {
            if (!CustomerFormValid()) return;
            Db.Execute(
                "INSERT INTO Customers (FirstName, LastName, Email, Phone, Address, RegistrationDate) VALUES (@f,@l,@e,@p,@a,CURDATE())",
                CustomerParams());
            ClearCustomerForm();
            RefreshAll();
        }

        private void UpdateCustomer()
        {
            if (selectedCustomerId == 0) { MessageBox.Show("Select a customer first."); return; }
            if (!CustomerFormValid()) return;
            Db.Execute("UPDATE Customers SET FirstName=@f, LastName=@l, Email=@e, Phone=@p, Address=@a WHERE CustomerID=@id", CustomerParams());
            RefreshAll();
        }

        private void DeleteCustomer()
        {
            if (selectedCustomerId == 0) { MessageBox.Show("Select a customer first."); return; }
            long orders = Convert.ToInt64(Db.Scalar("SELECT COUNT(*) FROM Orders WHERE CustomerID=@id", P("@id", selectedCustomerId)));
            if (orders > 0)
            {
                MessageBox.Show("This customer has orders and cannot be deleted.", "Cannot delete",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show("Delete this customer?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Db.Execute("DELETE FROM Customers WHERE CustomerID=@id", P("@id", selectedCustomerId));
            ClearCustomerForm();
            RefreshAll();
        }

        // ---------- Sales ----------
        private TabPage BuildSalesTab()
        {
            var page = new TabPage("Sales");

            cart = new DataTable();
            cart.Columns.Add("ProductID", typeof(int));
            cart.Columns.Add("Name", typeof(string));
            cart.Columns.Add("Qty", typeof(int));
            cart.Columns.Add("UnitPrice", typeof(decimal));
            cart.Columns.Add("LineTotal", typeof(decimal));

            page.Controls.Add(MakeLabel("Customer", 10, 15));
            cmbCustomer = new ComboBox { Left = 10, Top = 38, Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            page.Controls.Add(MakeLabel("Product", 245, 15));
            cmbProduct = new ComboBox { Left = 245, Top = 38, Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            page.Controls.Add(MakeLabel("Qty", 520, 15));
            numQty = new NumericUpDown { Left = 520, Top = 38, Width = 60, Minimum = 1, Maximum = 1000, Value = 1 };
            var btnAddCart = new Button { Text = "Add to cart", Left = 595, Top = 36, Width = 110 };
            var btnRemove = new Button { Text = "Remove", Left = 715, Top = 36, Width = 90 };
            var btnSell = new Button { Text = "Complete sale", Left = 815, Top = 36, Width = 120 };
            btnAddCart.Click += (s, e) => SafeRun(AddToCart);
            btnRemove.Click += (s, e) => RemoveFromCart();
            btnSell.Click += (s, e) => SafeRun(CompleteSale);

            gridCart = MakeGrid();
            gridCart.SetBounds(10, 80, 600, 200);
            gridCart.DataSource = cart;
            lblTotal = new Label { Left = 620, Top = 85, AutoSize = true, Font = new Font("Segoe UI", 14F, FontStyle.Bold), Text = "Total: 0.00" };

            page.Controls.Add(new Label { Text = "Recent orders", Left = 10, Top = 290, AutoSize = true });
            gridOrders = MakeGrid();
            gridOrders.SetBounds(10, 312, 1050, 220);
            gridOrders.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            page.Controls.AddRange(new Control[] { cmbCustomer, cmbProduct, numQty, btnAddCart, btnRemove, btnSell, gridCart, lblTotal, gridOrders });
            return page;
        }

        private void LoadSalesLookups()
        {
            object cust = cmbCustomer.SelectedValue, prod = cmbProduct.SelectedValue;

            var c = Db.Query("SELECT CustomerID, CONCAT(FirstName, ' ', LastName) AS FullName FROM Customers ORDER BY FirstName");
            cmbCustomer.DisplayMember = "FullName";
            cmbCustomer.ValueMember = "CustomerID";
            cmbCustomer.DataSource = c;

            var p = Db.Query("SELECT ProductID, CONCAT(Name, ' (stock ', StockQuantity, ')') AS Label FROM Products ORDER BY Name");
            cmbProduct.DisplayMember = "Label";
            cmbProduct.ValueMember = "ProductID";
            cmbProduct.DataSource = p;

            if (cust != null && !(cust is DataRowView)) cmbCustomer.SelectedValue = cust;
            if (prod != null && !(prod is DataRowView)) cmbProduct.SelectedValue = prod;
        }

        private void LoadOrders()
        {
            gridOrders.DataSource = Db.Query(
                @"SELECT o.OrderID, CONCAT(c.FirstName, ' ', c.LastName) AS Customer, o.OrderDate, o.TotalAmount, o.OrderStatus
                  FROM Orders o JOIN Customers c ON c.CustomerID = o.CustomerID
                  ORDER BY o.OrderID DESC LIMIT 100");
        }

        private void UpdateTotal()
        {
            decimal total = 0;
            foreach (DataRow r in cart.Rows) total += Convert.ToDecimal(r["LineTotal"]);
            lblTotal.Text = "Total: " + total.ToString("N2");
        }

        private void AddToCart()
        {
            if (cmbProduct.SelectedValue == null) return;
            int pid = Convert.ToInt32(cmbProduct.SelectedValue);
            int qty = (int)numQty.Value;

            DataTable p = Db.Query("SELECT Name, Price, StockQuantity FROM Products WHERE ProductID=@id", P("@id", pid));
            if (p.Rows.Count == 0) return;
            string name = Convert.ToString(p.Rows[0]["Name"]);
            decimal price = Convert.ToDecimal(p.Rows[0]["Price"]);
            int stock = Convert.ToInt32(p.Rows[0]["StockQuantity"]);

            int already = 0;
            DataRow existing = null;
            foreach (DataRow r in cart.Rows)
            {
                if (Convert.ToInt32(r["ProductID"]) == pid) { existing = r; already = Convert.ToInt32(r["Qty"]); }
            }

            if (already + qty > stock)
            {
                MessageBox.Show("Only " + stock + " in stock for " + name + ".", "Not enough stock",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (existing != null)
            {
                existing["Qty"] = already + qty;
                existing["LineTotal"] = (already + qty) * price;
            }
            else
            {
                cart.Rows.Add(pid, name, qty, price, qty * price);
            }
            UpdateTotal();
        }

        private void RemoveFromCart()
        {
            if (gridCart.CurrentRow == null) return;
            int idx = gridCart.CurrentRow.Index;
            if (idx >= 0 && idx < cart.Rows.Count) cart.Rows.RemoveAt(idx);
            UpdateTotal();
        }

        private void CompleteSale()
        {
            if (cmbCustomer.SelectedValue == null) { MessageBox.Show("Add a customer first."); return; }
            if (cart.Rows.Count == 0) { MessageBox.Show("The cart is empty."); return; }

            int customerId = Convert.ToInt32(cmbCustomer.SelectedValue);
            decimal total = 0;
            foreach (DataRow r in cart.Rows) total += Convert.ToDecimal(r["LineTotal"]);

            Db.InTransaction((con, tx) =>
            {
                var o = new MySqlCommand(
                    "INSERT INTO Orders (CustomerID, OrderDate, TotalAmount, OrderStatus) VALUES (@c, CURDATE(), @t, 'Completed')",
                    con, tx);
                o.Parameters.AddWithValue("@c", customerId);
                o.Parameters.AddWithValue("@t", total);
                o.ExecuteNonQuery();
                long orderId = o.LastInsertedId;

                foreach (DataRow r in cart.Rows)
                {
                    int pid = Convert.ToInt32(r["ProductID"]);
                    int qty = Convert.ToInt32(r["Qty"]);
                    decimal unit = Convert.ToDecimal(r["UnitPrice"]);

                    var d = new MySqlCommand(
                        "INSERT INTO OrderDetails (OrderID, ProductID, Quantity, UnitPrice) VALUES (@o,@p,@q,@u)", con, tx);
                    d.Parameters.AddWithValue("@o", orderId);
                    d.Parameters.AddWithValue("@p", pid);
                    d.Parameters.AddWithValue("@q", qty);
                    d.Parameters.AddWithValue("@u", unit);
                    d.ExecuteNonQuery();

                    var stockCmd = new MySqlCommand(
                        "UPDATE Products SET StockQuantity = StockQuantity - @q WHERE ProductID=@p AND StockQuantity >= @q", con, tx);
                    stockCmd.Parameters.AddWithValue("@q", qty);
                    stockCmd.Parameters.AddWithValue("@p", pid);
                    if (stockCmd.ExecuteNonQuery() == 0)
                        throw new InvalidOperationException("Not enough stock for \"" + Convert.ToString(r["Name"]) + "\". Sale cancelled.");

                    var invCmd = new MySqlCommand(
                        "UPDATE Inventory SET CurrentStock = CurrentStock - @q WHERE ProductID=@p", con, tx);
                    invCmd.Parameters.AddWithValue("@q", qty);
                    invCmd.Parameters.AddWithValue("@p", pid);
                    invCmd.ExecuteNonQuery();
                }
            });

            cart.Rows.Clear();
            UpdateTotal();
            MessageBox.Show("Sale completed.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            RefreshAll();
        }
    }
}
