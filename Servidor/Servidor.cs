
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Servidor
{
    class Servidor
    {
        private static TcpListener escuchador;
        private static readonly Protocolo.Protocolo protocolo = new Protocolo.Protocolo();

        static void Main(string[] args)
        {
            try
            {
                int puerto = 8080;
                escuchador = new TcpListener(IPAddress.Any, puerto);
                escuchador.Start();
                Console.WriteLine("Servidor inició en el puerto {0}...", puerto);

                while (true)
                {
                    TcpClient cliente = escuchador.AcceptTcpClient();
                    Console.WriteLine("Cliente conectado, endpoint: {0}",
                        cliente.Client.RemoteEndPoint);
                    Thread hiloCliente = new Thread(ManipuladorCliente);
                    hiloCliente.IsBackground = true;
                    hiloCliente.Start(cliente);
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Error de socket al iniciar el servidor: " + ex.Message);
            }
            finally
            {
                escuchador?.Stop();
            }
        }

        /// <summary>
        /// Atiende las solicitudes de un cliente conectado en un hilo independiente.
        /// </summary>
        private static void ManipuladorCliente(object obj)
        {
            TcpClient cliente = (TcpClient)obj;
            NetworkStream flujo = null;
            string direccionCliente = cliente.Client.RemoteEndPoint.ToString();

            try
            {
                flujo = cliente.GetStream();
                byte[] bufferRx = new byte[1024];
                int bytesRx;

                while ((bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length)) > 0)
                {
                    string mensajeRx = Encoding.UTF8.GetString(bufferRx, 0, bytesRx);
                    Console.WriteLine("Se recibió de [{0}]: {1}", direccionCliente, mensajeRx);

                    // Resolución del pedido delegada completamente a la clase Protocolo
                    string respuesta = protocolo.ResolverPedido(mensajeRx, direccionCliente);
                    Console.WriteLine("Se envió a [{0}]: {1}", direccionCliente, respuesta);

                    byte[] bufferTx = Encoding.UTF8.GetBytes(respuesta);
                    flujo.Write(bufferTx, 0, bufferTx.Length);
                }
            }
            catch (IOException)
            {
                // Captura la desconexión abrupta del cliente sin detener el servidor
                Console.WriteLine("El cliente {0} cerró la conexión abruptamente.", direccionCliente);
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Error de socket con el cliente {0}: {1}", direccionCliente, ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error inesperado con el cliente {0}: {1}", direccionCliente, ex.Message);
            }
            finally
            {
                flujo?.Close();
                cliente?.Close();
                Console.WriteLine("Conexión finalizada con {0}.", direccionCliente);
            }
        }
    }
}