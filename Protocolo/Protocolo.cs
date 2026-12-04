

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Protocolo
{
    public class Pedido
    {
        public string Comando { get; set; }
        public string[] Parametros { get; set; }

   
        public static Pedido Procesar(string mensaje)
        {
            var partes = mensaje.Trim().Split(' ');
            return new Pedido
            {
                Comando = partes[0].ToUpper(),
                Parametros = partes.Skip(1).ToArray()
            };
        }

        public override string ToString()
        {
            return $"{Comando} {string.Join(" ", Parametros)}".Trim();
        }
    }

    public class Respuesta
    {
        public string Estado { get; set; }
        public string Mensaje { get; set; }

        public override string ToString()
        {
            return $"{Estado} {Mensaje}".Trim();
        }
    }

    public class Protocolo
    {
        // Registro compartido de consultas por cliente y bloqueo para acceso concurrente por hilos
        private readonly Dictionary<string, int> listadoClientes = new Dictionary<string, int>();
        private readonly object bloqueoClientes = new object();

        public string HazOperacion(NetworkStream flujo, string comando, params string[] parametros)
        {
            if (flujo == null || !flujo.CanWrite)
            {
                return null;
            }

            try
            {
                Pedido pedido = new Pedido
                {
                    Comando = comando,
                    Parametros = parametros ?? new string[0]
                };

                byte[] bufferTx = Encoding.UTF8.GetBytes(pedido.ToString());
                flujo.Write(bufferTx, 0, bufferTx.Length);

                byte[] bufferRx = new byte[1024];
                int bytesRx = flujo.Read(bufferRx, 0, bufferRx.Length);
                if (bytesRx <= 0)
                {
                    return null;
                }

                string mensajeRx = Encoding.UTF8.GetString(bufferRx, 0, bytesRx);
                var partes = mensajeRx.Split(' ');

                Respuesta respuesta = new Respuesta
                {
                    Estado = partes[0],
                    Mensaje = string.Join(" ", partes.Skip(1).ToArray())
                };

                return respuesta.ToString();
            }
            catch (Exception ex) when (ex is SocketException || ex is IOException || ex is ObjectDisposedException)
            {
                return null;
            }
        }

        public string ResolverPedido(string mensajeRx, string direccionCliente)
        {
            Pedido pedido = Pedido.Procesar(mensajeRx);

            Respuesta respuesta = new Respuesta
            {
                Estado = "NOK",
                Mensaje = "Comando no reconocido"
            };

            switch (pedido.Comando)
            {
                case "INGRESO":
                    if (pedido.Parametros.Length == 2 &&
                        pedido.Parametros[0] == "root" &&
                        pedido.Parametros[1] == "admin20")
                    {
                        respuesta = new Respuesta
                        {
                            Estado = "OK",
                            Mensaje = "ACCESO_CONCEDIDO"
                        };
                    }
                    else
                    {
                        respuesta = new Respuesta
                        {
                            Estado = "NOK",
                            Mensaje = "ACCESO_NEGADO"
                        };
                    }
                    break;

                case "CALCULO":
                    if (pedido.Parametros.Length == 3)
                    {
                        string placa = pedido.Parametros[2].ToUpper().Trim();
                        if (ValidarPlaca(placa))
                        {
                            byte indicadorDia = ObtenerIndicadorDia(placa);
                            respuesta = new Respuesta
                            {
                                Estado = "OK",
                                Mensaje = $"{placa} {indicadorDia}"
                            };
                            ContadorCliente(direccionCliente);
                        }
                        else
                        {
                            respuesta.Mensaje = "Placa no válida";
                        }
                    }
                    break;

                case "CONTADOR":
                    lock (bloqueoClientes)
                    {
                        if (listadoClientes.ContainsKey(direccionCliente))
                        {
                            respuesta = new Respuesta
                            {
                                Estado = "OK",
                                Mensaje = listadoClientes[direccionCliente].ToString()
                            };
                        }
                        else
                        {
                            respuesta.Mensaje = "No hay solicitudes previas";
                        }
                    }
                    break;
            }

            return respuesta.ToString();
        }


        private bool ValidarPlaca(string placa)
        {
            return Regex.IsMatch(placa, @"^[A-Z]{3}[0-9]{4}$");
        }

        private byte ObtenerIndicadorDia(string placa)
        {
            int ultimoDigito = int.Parse(placa.Substring(6, 1));
            switch (ultimoDigito)
            {
                case 1:
                case 2:
                    return 0b00100000; // Lunes
                case 3:
                case 4:
                    return 0b00010000; // Martes
                case 5:
                case 6:
                    return 0b00001000; // Miércoles
                case 7:
                case 8:
                    return 0b00000100; // Jueves
                case 9:
                case 0:
                    return 0b00000010; // Viernes
                default:
                    return 0;
            }
        }


        private void ContadorCliente(string direccionCliente)
        {
            lock (bloqueoClientes)
            {
                if (listadoClientes.ContainsKey(direccionCliente))
                {
                    listadoClientes[direccionCliente]++;
                }
                else
                {
                    listadoClientes[direccionCliente] = 1;
                }
            }
        }
    }
}