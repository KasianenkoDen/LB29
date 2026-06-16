using System;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace UdpChat
{
    public partial class Form1 : Form
    {
        bool alive = false; // чи буде працювати потік для приймання
        UdpClient client;

        // Зробив ці змінні не const, щоб можна було змінювати їх з форми (Індивідуальне завдання)
        int LOCALPORT = 8001;
        int REMOTEPORT = 8001;
        int TTL = 20;
        string HOST = "235.5.5.1";

        IPAddress groupAddress; // адреса для групового розсилання
        string userName; // ім'я користувача в чаті

        // Елементи форми
        TextBox userNameTextBox;
        TextBox messageTextBox;
        RichTextBox chatTextBox;
        Button loginButton;
        Button logoutButton;
        Button sendButton;

        // Елементи для індивідуального завдання
        TextBox hostTextBox;
        TextBox portTextBox;
        Button fontButton;
        Button saveLogButton;

        public Form1()
        {
            this.Text = "UDP Chat";
            this.Size = new Size(500, 500);

            userNameTextBox = new TextBox() { Location = new Point(10, 10), Width = 100 };

            // Поля для налаштування адреси та порту
            hostTextBox = new TextBox() { Location = new Point(120, 10), Width = 100, Text = "235.5.5.1" };
            portTextBox = new TextBox() { Location = new Point(230, 10), Width = 50, Text = "8001" };

            loginButton = new Button() { Location = new Point(290, 8), Text = "Вхід", Width = 80 };
            logoutButton = new Button() { Location = new Point(380, 8), Text = "Вихід", Enabled = false, Width = 80 };

            chatTextBox = new RichTextBox() { Location = new Point(10, 40), Size = new Size(450, 300), ReadOnly = true };

            messageTextBox = new TextBox() { Location = new Point(10, 350), Width = 350 };
            sendButton = new Button() { Location = new Point(370, 348), Text = "Відправити", Enabled = false, Width = 90 };

            // Кнопки для налаштування шрифту і збереження логу
            fontButton = new Button() { Location = new Point(10, 400), Text = "Шрифт", Width = 100 };
            saveLogButton = new Button() { Location = new Point(120, 400), Text = "Зберегти лог", Width = 150 };

            this.Controls.Add(userNameTextBox);
            this.Controls.Add(hostTextBox);
            this.Controls.Add(portTextBox);
            this.Controls.Add(loginButton);
            this.Controls.Add(logoutButton);
            this.Controls.Add(chatTextBox);
            this.Controls.Add(messageTextBox);
            this.Controls.Add(sendButton);
            this.Controls.Add(fontButton);
            this.Controls.Add(saveLogButton);

            loginButton.Click += loginButton_Click;
            logoutButton.Click += logoutButton_Click;
            sendButton.Click += sendButton_Click;
            fontButton.Click += fontButton_Click;
            saveLogButton.Click += saveLogButton_Click;

            this.FormClosing += Form1_FormClosing;
        }

        // обробник натискання кнопки loginButton
        private void loginButton_Click(object sender, EventArgs e)
        {
            userName = userNameTextBox.Text;
            userNameTextBox.ReadOnly = true;

            // Зчитуємо параметри з текстових полів (Індивідуальне завдання)
            HOST = hostTextBox.Text;
            LOCALPORT = int.Parse(portTextBox.Text);
            REMOTEPORT = LOCALPORT;

            try
            {
                groupAddress = IPAddress.Parse(HOST);
                client = new UdpClient(LOCALPORT);
                // підєднання до групового розсилання
                client.JoinMulticastGroup(groupAddress, TTL);

                // задача на приймання повідомлень
                Task receiveTask = new Task(ReceiveMessages);
                receiveTask.Start();

                // перше повідомлення про вхід нового користувача
                string message = userName + " вошел в чат";
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, HOST, REMOTEPORT);

                loginButton.Enabled = false;
                logoutButton.Enabled = true;
                sendButton.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // метод приймання повідомлення
        private void ReceiveMessages()
        {
            alive = true;
            try
            {
                while (alive)
                {
                    IPEndPoint remoteIp = null;
                    byte[] data = client.Receive(ref remoteIp);
                    string message = Encoding.Unicode.GetString(data);

                    // добавляем полученное сообщение в текстовое поле
                    this.Invoke(new MethodInvoker(() =>
                    {
                        string time = DateTime.Now.ToShortTimeString();
                        chatTextBox.Text = time + " " + message + "\r\n" + chatTextBox.Text;
                    }));
                }
            }
            catch (ObjectDisposedException)
            {
                if (!alive) return;
                throw;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // обробник натискання кнопки sendButton
        private void sendButton_Click(object sender, EventArgs e)
        {
            try
            {
                string message = String.Format("{0}: {1}", userName, messageTextBox.Text);
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, HOST, REMOTEPORT);
                messageTextBox.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // обробник натискання кнопки logoutButton
        private void logoutButton_Click(object sender, EventArgs e)
        {
            ExitChat();
        }

        // вихід з чату
        private void ExitChat()
        {
            string message = userName + " покидает чат";
            byte[] data = Encoding.Unicode.GetBytes(message);
            client.Send(data, data.Length, HOST, REMOTEPORT);
            client.DropMulticastGroup(groupAddress);
            alive = false;
            client.Close();

            loginButton.Enabled = true;
            logoutButton.Enabled = false;
            sendButton.Enabled = false;
            userNameTextBox.ReadOnly = false;
        }

        // обработчик события закрытия формы
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (alive)
                ExitChat();
        }

        // --- Функції для індивідуального завдання ---

        // Зміна шрифту
        private void fontButton_Click(object sender, EventArgs e)
        {
            FontDialog fd = new FontDialog();
            if (fd.ShowDialog() == DialogResult.OK)
            {
                chatTextBox.Font = fd.Font;
            }
        }

        // Збереження логу чату у файл
        private void saveLogButton_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Text files (*.txt)|*.txt";
            sfd.FileName = "chat_log.txt";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                File.WriteAllText(sfd.FileName, chatTextBox.Text);
                MessageBox.Show("Лог чату успішно збережено!");
            }
        }
    }
}