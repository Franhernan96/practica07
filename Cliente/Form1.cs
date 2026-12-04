
using System;
using System.Linq;
using System.Net.Sockets;
using System.Windows.Forms;

namespace Cliente
{
    public partial class FrmValidador : Form
    {
        private TcpClient remoto;
        private NetworkStream flujo;
        private readonly Protocolo.Protocolo protocolo = new Protocolo.Protocolo();

        public FrmValidador()
        {
            InitializeComponent();
        }

        private void FrmValidador_Load(object sender, EventArgs e)
        {
            try
            {
                // Se mantiene abierta la conexión durante el ciclo de vida del formulario
                remoto = new TcpClient("127.0.0.1", 8080);
                flujo = remoto.GetStream();
            }
            catch (SocketException ex)
            {
                MessageBox.Show("No se pudo establecer conexión: " + ex.Message,
                    "ERROR");
                flujo = null;
                remoto = null;
            }

            panPlaca.Enabled = false;
            chkLunes.Enabled = false;
            chkMartes.Enabled = false;
            chkMiercoles.Enabled = false;
            chkJueves.Enabled = false;
            chkViernes.Enabled = false;
            chkDomingo.Enabled = false;
            chkSabado.Enabled = false;
        }

        private void btnIniciar_Click(object sender, EventArgs e)
        {
            if (flujo == null)
            {
                MessageBox.Show("No hay conexión con el servidor.", "ERROR");
                return;
            }

            string usuario = txtUsuario.Text.Trim();
            string contraseña = txtPassword.Text.Trim();
            if (usuario == "" || contraseña == "")
            {
                MessageBox.Show("Se requiere el ingreso de usuario y contraseña",
                    "ADVERTENCIA");
                return;
            }

            // Delegación de la operación al objeto Protocolo
            string respuesta = protocolo.HazOperacion(flujo, "INGRESO", usuario, contraseña);
            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error de comunicación con el servidor.", "ERROR");
                return;
            }

            if (respuesta == "OK ACCESO_CONCEDIDO")
            {
                panPlaca.Enabled = true;
                panLogin.Enabled = false;
                MessageBox.Show("Acceso concedido", "INFORMACIÓN");
                txtModelo.Focus();
            }
            else if (respuesta == "NOK ACCESO_NEGADO")
            {
                panPlaca.Enabled = false;
                panLogin.Enabled = true;
                MessageBox.Show("No se pudo ingresar, revise credenciales",
                    "ERROR");
                txtUsuario.Focus();
            }
        }

        private void btnConsultar_Click(object sender, EventArgs e)
        {
            if (flujo == null)
            {
                MessageBox.Show("No hay conexión con el servidor.", "ERROR");
                return;
            }

            string modelo = txtModelo.Text.Trim();
            string marca = txtMarca.Text.Trim();
            string placa = txtPlaca.Text.Trim();

            string respuesta = protocolo.HazOperacion(flujo, "CALCULO", modelo, marca, placa);
            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error de comunicación con el servidor.", "ERROR");
                return;
            }

            var partes = respuesta.Split(' ');
            if (partes[0] == "NOK")
            {
                MessageBox.Show("Error en la solicitud.", "ERROR");
                chkLunes.Checked = false;
                chkMartes.Checked = false;
                chkMiercoles.Checked = false;
                chkJueves.Checked = false;
                chkViernes.Checked = false;
            }
            else
            {
                string mensajeDetalle = string.Join(" ", partes.Skip(1));
                MessageBox.Show("Se recibió: " + mensajeDetalle, "INFORMACIÓN");

                byte resultado = Byte.Parse(partes[2]);
                switch (resultado)
                {
                    case 0b00100000:
                        chkLunes.Checked = true;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00010000:
                        chkMartes.Checked = true;
                        chkLunes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00001000:
                        chkMiercoles.Checked = true;
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00000100:
                        chkJueves.Checked = true;
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkViernes.Checked = false;
                        break;
                    case 0b00000010:
                        chkViernes.Checked = true;
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        break;
                    default:
                        chkLunes.Checked = false;
                        chkMartes.Checked = false;
                        chkMiercoles.Checked = false;
                        chkJueves.Checked = false;
                        chkViernes.Checked = false;
                        break;
                }
            }
        }

        private void btnNumConsultas_Click(object sender, EventArgs e)
        {
            if (flujo == null)
            {
                MessageBox.Show("No hay conexión con el servidor.", "ERROR");
                return;
            }

            string respuesta = protocolo.HazOperacion(flujo, "CONTADOR", "hola");
            if (respuesta == null)
            {
                MessageBox.Show("Hubo un error de comunicación con el servidor.", "ERROR");
                return;
            }

            var partes = respuesta.Split(' ');
            if (partes[0] == "NOK")
            {
                MessageBox.Show("Error en la solicitud: " + string.Join(" ", partes.Skip(1)),
                    "ERROR");
            }
            else
            {
                MessageBox.Show("El número de pedidos recibidos en este cliente es " + partes[1],
                    "INFORMACIÓN");
            }
        }

        private void FrmValidador_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Liberación ordenada de recursos de red al cerrar la ventana
            flujo?.Close();
            if (remoto != null && remoto.Connected)
            {
                remoto.Close();
            }
        }
    }
}