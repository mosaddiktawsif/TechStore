using System;
using System.Drawing;
using System.Windows.Forms;

namespace TechStore
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            txtPass.UseSystemPasswordChar = true;
            this.AcceptButton = btnlogin;
            this.VisibleChanged += (s, e) =>
            {
                if (Visible) { txtUser.Clear(); txtPass.Clear(); txtUser.Focus(); }
            };
        }

        private void label3_Click(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
        private void label2_Click(object sender, EventArgs e) { }
        private void lblpass_Click(object sender, EventArgs e) { }

        private void btnclear_Click(object sender, EventArgs e)
        {
            txtUser.Clear();
            txtPass.Clear();
        }

        private void btnlogin_Click(object sender, EventArgs e)
        {
            if (txtUser.Text != "admin" || txtPass.Text != "admin")
            {
                MessageBox.Show("Wrong Credentials", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            
            try
            {
                Db.Scalar("SELECT 1");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Cannot connect to the database.\n\n" +
                    "1. Is MySQL started in the XAMPP Control Panel?\n" +
                    "2. Did you import TechStore.sql in phpMyAdmin?\n" +
                    "3. Do the settings in Db.cs match (port, user, password)?\n\n" +
                    "Details: " + ex.Message,
                    "Database connection failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            AdminForm ad = new AdminForm(this);
            ad.Show();
            this.Hide();
        }
    }
}
