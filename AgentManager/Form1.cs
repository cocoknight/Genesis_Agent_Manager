using AgentManager.Infrastructure.Configuration;
using AgentManager.Infrastructure.Logging;
using AgentManager.RestApi;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AgentManager
{
    public partial class Form1 : Form
    {
        // GenesisLab REST Server
        private GenesisLabApiServer _server;

        // Manager Logger
        private ManagerLogger _logger;

        // Server Configuration
        private ServerConfiguration _config;

        private bool _serverStarted = false;

        public Form1()
        {
            InitializeComponent();

            label1.AutoSize = false;
            label1.Dock = DockStyle.Fill;
            label1.TextAlign =
                System.Drawing.ContentAlignment.MiddleCenter;

            label1.Text = "Genesis Agent Manager Initializing...";

            // Form이 처음 표시될 때 REST 서버 시작
            this.Shown += Form1_Shown;

            // Form 종료 시 REST 서버 종료
            this.FormClosing += Form1_FormClosing;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // 기존 Designer 이벤트 유지
        }

        private async void Form1_Shown(object sender, EventArgs e)
        {
            if (_serverStarted)
                return;

            try
            {
                label1.Text = "Starting GenesisLab REST Server...";

                // 1. Logger 생성
                _logger = new ManagerLogger();

                _logger.Info(
                    "[Form1] GenesisAgentManager Starting");

                // 2. Configuration 로딩
                _config = ServerConfiguration.Load();

                _logger.Info(
                    "[Form1] Server Prefix = " +
                    _config.ListenerPrefix);

                // 3. REST Server 생성
                _server = new GenesisLabApiServer(
                    _config,
                    _logger);

                // 4. REST Server 시작
                await _server.StartAsync();

                // 5. 시작 성공
                _serverStarted = true;

                _logger.Info(
                    "[Form1] REST Server Started Successfully");

                label1.Text =
                    "Genesis Agent Manager\n\n" +
                    "REST Server : RUNNING\n\n" +
                    "Host : " + _config.Host + "\n" +
                    "Port : " + _config.Port + "\n\n" +
                    "API : " + _config.ApiUrl;

                label1.ForeColor =
                    System.Drawing.Color.Green;
            }
            catch (HttpListenerException ex)
            {
                _serverStarted = false;

                label1.Text =
                    "REST Server START FAILED\n\n" +
                    "ErrorCode : " + ex.ErrorCode + "\n" +
                    "Message : " + ex.Message;

                label1.ForeColor =
                    System.Drawing.Color.Red;

                if (_logger != null)
                {
                    _logger.Error(ex.ToString());
                }

                MessageBox.Show(
                    ex.ToString(),
                    "HttpListener Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                _serverStarted = false;

                label1.Text =
                    "REST Server START FAILED\n\n" +
                    ex.Message;

                label1.ForeColor =
                    System.Drawing.Color.Red;

                if (_logger != null)
                {
                    _logger.Error(ex.ToString());
                }

                MessageBox.Show(
                    ex.ToString(),
                    "Genesis Agent Manager Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void Form1_FormClosing(
            object sender,
            FormClosingEventArgs e)
        {
            try
            {
                if (_server != null)
                {
                    _server.Dispose();
                    _server = null;
                }

                _serverStarted = false;

                if (_logger != null)
                {
                    _logger.Info(
                        "[Form1] GenesisAgentManager Stopped");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    "[Form1] Shutdown Error: " + ex);
            }
        }
    }


}
