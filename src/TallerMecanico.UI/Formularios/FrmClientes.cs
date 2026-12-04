using System.ComponentModel;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.UI.Comun;

namespace TallerMecanico.UI.Formularios;

/// <summary>
/// Módulo de clientes y vehículos: búsqueda en tiempo real, alta, edición, baja lógica,
/// reactivación y eliminación física.
/// </summary>
[DesignerCategory("Code")]
public class FrmClientes : FormularioBase
{
    private readonly TextBox _txtBuscar = Ui.Texto("txtBuscarCliente");
    private readonly CheckBox _chkMostrarInactivos = Ui.Casilla("chkMostrarInactivos");
    private readonly DataGridView _dgvClientes = Ui.Tabla("dgvClientes");
    private readonly TextBox _txtNombre = Ui.Texto("txtNombreCliente");
    private readonly TextBox _txtTelefono = Ui.Texto("txtTelefono", 10);
    private readonly TextBox _txtEmail = Ui.Texto("txtEmail", 120);
    private readonly CheckBox _chkEsMiembro = Ui.Casilla("chkEsMiembro");
    private readonly Label _lblEstadoClienteValor = Ui.Valor("lblEstadoClienteValor", true);
    private readonly Button _btnNuevoCliente = Ui.Boton("btnNuevoCliente");
    private readonly Button _btnGuardarCliente = Ui.Boton("btnGuardarCliente", true);
    private readonly Button _btnBajaCliente = Ui.Boton("btnBajaCliente");
    private readonly Button _btnEliminarCliente = Ui.Boton("btnEliminarCliente");
    private readonly DataGridView _dgvVehiculos = Ui.Tabla("dgvVehiculos");
    private readonly TextBox _txtPlaca = Ui.Texto("txtPlaca", 10);
    private readonly TextBox _txtMarca = Ui.Texto("txtMarca", 50);
    private readonly TextBox _txtModelo = Ui.Texto("txtModelo", 50);
    private readonly NumericUpDown _nudAnio = Ui.Numero("nudAnio", 1950, DateTime.Today.Year + 1);
    private readonly TextBox _txtColor = Ui.Texto("txtColor", 30);
    private readonly Button _btnNuevoVehiculo = Ui.Boton("btnNuevoVehiculo");
    private readonly Button _btnGuardarVehiculo = Ui.Boton("btnGuardarVehiculo", true);
    private readonly Button _btnBajaVehiculo = Ui.Boton("btnBajaVehiculo");
    private readonly ErrorProvider _errValidacion = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    private readonly System.Windows.Forms.Timer _tmrBusqueda = new() { Interval = 300 };

    private Cliente _clienteActual = new();
    private Vehiculo _vehiculoActual = new();
    private bool _sincronizando;

    /// <summary>
    /// Construye el formulario.
    /// </summary>
    public FrmClientes()
    {
        Name = "FrmClientes";
        Size = new Size(1250, 760);
        MinimumSize = new Size(1000, 640);
        ConstruirInterfaz();
        ConectarEventos();
    }

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _nudAnio.Value = DateTime.Today.Year;
        CargarClientes();
        LimpiarCliente();
        _txtBuscar.Focus();
    }

    /// <inheritdoc />
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _tmrBusqueda.Dispose();
        _errValidacion.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>Atajos: Ctrl+N nuevo, Ctrl+S guardar, F5 recargar, Ctrl+F buscar.</summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.N)
        {
            LimpiarCliente();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.S)
        {
            GuardarCliente();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.F)
        {
            _txtBuscar.Focus();
            _txtBuscar.SelectAll();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.F5)
        {
            CargarClientes();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void AlTraducir()
    {
        MostrarEstadoCliente();
        _errValidacion.Clear();
    }

    /// <summary>Construye la distribución de controles.</summary>
    private void ConstruirInterfaz()
    {
        // Barra de búsqueda
        var tlpBusqueda = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3, Padding = new Padding(8) };
        tlpBusqueda.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpBusqueda.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tlpBusqueda.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpBusqueda.Controls.Add(Ui.Etiqueta("lblBuscarCliente"), 0, 0);
        tlpBusqueda.Controls.Add(_txtBuscar, 1, 0);
        tlpBusqueda.Controls.Add(_chkMostrarInactivos, 2, 0);

        // Tabla de clientes
        Ui.Columna(_dgvClientes, "colId", nameof(Cliente.Id), 25).AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        Ui.Columna(_dgvClientes, "colNombre", nameof(Cliente.Nombre), 140);
        Ui.Columna(_dgvClientes, "colTelefono", nameof(Cliente.Telefono), 70).AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        Ui.Columna(_dgvClientes, "colEmail", nameof(Cliente.Email), 120);
        Ui.ColumnaCasilla(_dgvClientes, "colMiembro", nameof(Cliente.EsMiembro), 60);
        Ui.ColumnaCasilla(_dgvClientes, "colActivo", nameof(Cliente.Activo), 52);

        // Datos del cliente
        var grpDatosCliente = Ui.Grupo("grpDatosCliente", DockStyle.Top);
        grpDatosCliente.AutoSize = true;
        var rejillaCliente = Ui.RejillaCampos(
            (Ui.Etiqueta("lblNombreCliente"), _txtNombre),
            (Ui.Etiqueta("lblTelefono"), _txtTelefono),
            (Ui.Etiqueta("lblEmail"), _txtEmail),
            (Ui.Etiqueta("lblEstadoCliente"), _lblEstadoClienteValor),
            (null, _chkEsMiembro));
        var barraCliente = Ui.BarraBotones(_btnNuevoCliente, _btnGuardarCliente, _btnBajaCliente, _btnEliminarCliente);
        grpDatosCliente.Controls.Add(barraCliente);
        grpDatosCliente.Controls.Add(rejillaCliente);
        Ui.NormalizarHijos(grpDatosCliente);

        // Vehículos
        Ui.Columna(_dgvVehiculos, "colPlaca", nameof(Vehiculo.Placa), 60);
        Ui.Columna(_dgvVehiculos, "colMarca", nameof(Vehiculo.Marca), 70);
        Ui.Columna(_dgvVehiculos, "colModelo", nameof(Vehiculo.Modelo), 70);
        Ui.Columna(_dgvVehiculos, "colAnio", nameof(Vehiculo.Anio), 40);
        Ui.Columna(_dgvVehiculos, "colColor", nameof(Vehiculo.Color), 50);
        Ui.ColumnaCasilla(_dgvVehiculos, "colActivo", nameof(Vehiculo.Activo), 40);
        _txtPlaca.CharacterCasing = CharacterCasing.Upper;
        _nudAnio.ThousandsSeparator = false;

        var grpVehiculos = Ui.Grupo("grpVehiculos");
        var tlpVehiculos = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        tlpVehiculos.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tlpVehiculos.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tlpVehiculos.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var rejillaVehiculo = Ui.RejillaCampos(
            (Ui.Etiqueta("lblPlaca"), _txtPlaca),
            (Ui.Etiqueta("lblMarca"), _txtMarca),
            (Ui.Etiqueta("lblModelo"), _txtModelo),
            (Ui.Etiqueta("lblAnio"), _nudAnio),
            (Ui.Etiqueta("lblColor"), _txtColor));
        tlpVehiculos.Controls.Add(_dgvVehiculos, 0, 0);
        tlpVehiculos.Controls.Add(rejillaVehiculo, 0, 1);
        tlpVehiculos.Controls.Add(Ui.BarraBotones(_btnNuevoVehiculo, _btnGuardarVehiculo, _btnBajaVehiculo), 0, 2);
        grpVehiculos.Controls.Add(tlpVehiculos);
        Ui.NormalizarHijos(grpVehiculos);

        var pnlDerecho = new Panel { Dock = DockStyle.Fill };
        pnlDerecho.Controls.Add(grpVehiculos);
        pnlDerecho.Controls.Add(grpDatosCliente);

        var spcClientes = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 6 };
        spcClientes.Panel1.Controls.Add(_dgvClientes);
        spcClientes.Panel1.Padding = new Padding(8, 0, 0, 8);
        spcClientes.Panel2.Controls.Add(pnlDerecho);

        Controls.Add(spcClientes);
        Controls.Add(tlpBusqueda);
        Load += (_, _) => spcClientes.SplitterDistance = (int)(ClientSize.Width * 0.45);
    }

    /// <summary>Conecta los manejadores de eventos (teclado, tabla, botones, temporizador).</summary>
    private void ConectarEventos()
    {
        // Búsqueda en tiempo real con retardo para no consultar la BD en cada tecla.
        _txtBuscar.TextChanged += (_, _) =>
        {
            _tmrBusqueda.Stop();
            _tmrBusqueda.Start();
        };
        _txtBuscar.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                _tmrBusqueda.Stop();
                CargarClientes();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Down)
            {
                _dgvClientes.Focus();
            }
        };
        _tmrBusqueda.Tick += (_, _) =>
        {
            _tmrBusqueda.Stop();
            CargarClientes();
        };
        _chkMostrarInactivos.CheckedChanged += (_, _) => CargarClientes();

        // Tabla: selección, formato de inactivos y tecla Supr.
        _dgvClientes.SelectionChanged += (_, _) =>
        {
            if (!_sincronizando)
            {
                DiferirSiHayHandle(MostrarClienteSeleccionado);
            }
        };
        _dgvClientes.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _dgvClientes.Rows[e.RowIndex].DataBoundItem is Cliente { Activo: false } && e.CellStyle is not null)
            {
                e.CellStyle.ForeColor = Color.Gray;
            }
        };
        _dgvClientes.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete)
            {
                CambiarEstadoCliente();
                e.Handled = true;
            }
        };
        _dgvVehiculos.SelectionChanged += (_, _) => DiferirSiHayHandle(MostrarVehiculoSeleccionado);

        // Validación de teclado: el teléfono solo acepta dígitos.
        _txtTelefono.KeyPress += (_, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
                System.Media.SystemSounds.Beep.Play();
            }
        };
        _txtPlaca.KeyPress += (_, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsLetterOrDigit(e.KeyChar) && e.KeyChar != '-')
            {
                e.Handled = true;
            }
        };

        _btnNuevoCliente.Click += (_, _) => LimpiarCliente();
        _btnGuardarCliente.Click += (_, _) => GuardarCliente();
        _btnBajaCliente.Click += (_, _) => CambiarEstadoCliente();
        _btnEliminarCliente.Click += (_, _) => EliminarCliente();
        _btnNuevoVehiculo.Click += (_, _) => LimpiarVehiculo();
        _btnGuardarVehiculo.Click += (_, _) => GuardarVehiculo();
        _btnBajaVehiculo.Click += (_, _) => DarDeBajaVehiculo();
    }

    /// <summary>Consulta los clientes según el texto de búsqueda.</summary>
    private void CargarClientes()
    {
        try
        {
            var idSeleccionado = _clienteActual.Id;
            var clientes = ServiciosApp.Clientes.Buscar(_txtBuscar.Text, _chkMostrarInactivos.Checked);
            var indice = clientes.FindIndex(c => c.Id == idSeleccionado);

            // Al reasignar el origen de datos la tabla selecciona sola la primera fila; mientras se
            // recarga se ignoran esos eventos para no reemplazar el cliente que se está editando.
            _sincronizando = true;
            try
            {
                _dgvClientes.DataSource = clientes;
                SeleccionarFila(_dgvClientes, indice);
            }
            finally
            {
                _sincronizando = false;
            }

            if (indice >= 0)
            {
                MostrarClienteSeleccionado();
            }
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Selecciona una fila o ninguna si el índice es negativo.</summary>
    /// <param name="tabla">Tabla.</param>
    /// <param name="indice">Índice.</param>
    private static void SeleccionarFila(DataGridView tabla, int indice)
    {
        tabla.ClearSelection();
        if (indice >= 0 && indice < tabla.Rows.Count)
        {
            tabla.CurrentCell = tabla.Rows[indice].Cells[0];
            tabla.Rows[indice].Selected = true;
        }
    }

    /// <summary>Copia el cliente seleccionado a los campos de edición.</summary>
    private void MostrarClienteSeleccionado()
    {
        if (_dgvClientes.CurrentRow?.DataBoundItem is not Cliente cliente || !_dgvClientes.CurrentRow.Selected)
        {
            return;
        }

        _clienteActual = cliente;
        _txtNombre.Text = cliente.Nombre;
        _txtTelefono.Text = cliente.Telefono;
        _txtEmail.Text = cliente.Email;
        _chkEsMiembro.Checked = cliente.EsMiembro;
        _errValidacion.Clear();
        MostrarEstadoCliente();
        CargarVehiculos();
    }

    /// <summary>Muestra el estado del cliente y ajusta el texto del botón de baja.</summary>
    private void MostrarEstadoCliente()
    {
        var esNuevo = _clienteActual.EsNueva;
        _lblEstadoClienteValor.Text = esNuevo
            ? Localizador.T("Estado.Nuevo")
            : Localizador.T(_clienteActual.Activo ? "Estado.Activo" : "Estado.Inactivo");
        _lblEstadoClienteValor.ForeColor = _clienteActual.Activo ? Color.SeaGreen : Tema.Peligro;
        _btnBajaCliente.Text = Localizador.T(_clienteActual.Activo || esNuevo ? "btnBajaCliente" : "btnReactivarCliente");
        _btnBajaCliente.Enabled = _btnEliminarCliente.Enabled = !esNuevo;
        _btnNuevoVehiculo.Enabled = _btnGuardarVehiculo.Enabled = !esNuevo && _clienteActual.Activo;
    }

    /// <summary>Prepara el formulario para capturar un cliente nuevo.</summary>
    private void LimpiarCliente()
    {
        _clienteActual = new Cliente();
        _txtNombre.Clear();
        _txtTelefono.Clear();
        _txtEmail.Clear();
        _chkEsMiembro.Checked = false;
        _errValidacion.Clear();
        _dgvClientes.ClearSelection();
        _dgvVehiculos.DataSource = null;
        LimpiarVehiculo();
        MostrarEstadoCliente();
        _txtNombre.Focus();
    }

    /// <summary>Valida y guarda el cliente.</summary>
    private void GuardarCliente()
    {
        var cliente = new Cliente
        {
            Id = _clienteActual.Id,
            Nombre = _txtNombre.Text,
            Telefono = _txtTelefono.Text,
            Email = _txtEmail.Text,
            EsMiembro = _chkEsMiembro.Checked,
            Activo = _clienteActual.Activo
        };

        // Retroalimentación visual junto a cada campo con error.
        _errValidacion.Clear();
        var errores = Servicios.Negocio.ClienteServicio.Validar(cliente);
        MarcarError(errores, "Error.NombreRequerido", _txtNombre);
        MarcarError(errores, "Error.NombreLargo", _txtNombre);
        MarcarError(errores, "Error.TelefonoInvalido", _txtTelefono);
        MarcarError(errores, "Error.EmailInvalido", _txtEmail);
        if (errores.Count > 0)
        {
            Mensajes.Advertencia(this, errores[0]);
            return;
        }

        try
        {
            var esNuevo = cliente.EsNueva;
            ServiciosApp.Clientes.Guardar(cliente);
            _clienteActual = cliente;
            CargarClientes();
            Mensajes.Info(this, esNuevo ? "Mensaje.ClienteCreado" : "Mensaje.ClienteActualizado", cliente.Nombre);
            if (esNuevo)
            {
                MostrarEstadoCliente();
                _txtPlaca.Focus();
            }
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Marca un control con el error traducido si la clave está en la lista.</summary>
    /// <param name="errores">Errores.</param>
    /// <param name="clave">Clave a buscar.</param>
    /// <param name="control">Control a marcar.</param>
    private void MarcarError(List<string> errores, string clave, Control control)
    {
        if (errores.Contains(clave))
        {
            _errValidacion.SetError(control, Localizador.T(clave));
        }
    }

    /// <summary>Baja lógica o reactivación del cliente.</summary>
    private void CambiarEstadoCliente()
    {
        if (_clienteActual.EsNueva)
        {
            return;
        }

        try
        {
            if (_clienteActual.Activo)
            {
                if (!Mensajes.Confirmar(this, "Mensaje.ConfirmarBajaCliente", _clienteActual.Nombre))
                {
                    return;
                }

                ServiciosApp.Clientes.DarDeBaja(_clienteActual.Id);
                _clienteActual.Activo = false;
            }
            else
            {
                ServiciosApp.Clientes.Reactivar(_clienteActual.Id);
                _clienteActual.Activo = true;
            }

            CargarClientes();
            MostrarEstadoCliente();
            CargarVehiculos();
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Eliminación física (solo clientes sin órdenes).</summary>
    private void EliminarCliente()
    {
        if (_clienteActual.EsNueva || !Mensajes.Confirmar(this, "Mensaje.ConfirmarEliminarCliente", _clienteActual.Nombre))
        {
            return;
        }

        try
        {
            ServiciosApp.Clientes.EliminarDefinitivo(_clienteActual.Id);
            LimpiarCliente();
            CargarClientes();
            Mensajes.Info(this, "Mensaje.ClienteEliminado");
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Carga los vehículos del cliente actual.</summary>
    private void CargarVehiculos()
    {
        if (_clienteActual.EsNueva)
        {
            _dgvVehiculos.DataSource = null;
            return;
        }

        try
        {
            _dgvVehiculos.DataSource = ServiciosApp.Clientes.ObtenerVehiculos(_clienteActual.Id, incluirInactivos: true);
            _dgvVehiculos.ClearSelection();
            LimpiarVehiculo();
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Copia el vehículo seleccionado a los campos.</summary>
    private void MostrarVehiculoSeleccionado()
    {
        if (_dgvVehiculos.CurrentRow?.DataBoundItem is not Vehiculo vehiculo || !_dgvVehiculos.CurrentRow.Selected)
        {
            return;
        }

        _vehiculoActual = vehiculo;
        _txtPlaca.Text = vehiculo.Placa;
        _txtMarca.Text = vehiculo.Marca;
        _txtModelo.Text = vehiculo.Modelo;
        _nudAnio.Value = Math.Clamp(vehiculo.Anio, (int)_nudAnio.Minimum, (int)_nudAnio.Maximum);
        _txtColor.Text = vehiculo.Color;
        _btnBajaVehiculo.Enabled = vehiculo.Activo;
    }

    /// <summary>Limpia los campos del vehículo.</summary>
    private void LimpiarVehiculo()
    {
        _vehiculoActual = new Vehiculo();
        _txtPlaca.Clear();
        _txtMarca.Clear();
        _txtModelo.Clear();
        _txtColor.Clear();
        _nudAnio.Value = Math.Min(DateTime.Today.Year, (int)_nudAnio.Maximum);
        _btnBajaVehiculo.Enabled = false;
    }

    /// <summary>Valida y guarda el vehículo.</summary>
    private void GuardarVehiculo()
    {
        if (_clienteActual.EsNueva)
        {
            Mensajes.Advertencia(this, "Error.GuardeClientePrimero");
            return;
        }

        var vehiculo = new Vehiculo
        {
            Id = _vehiculoActual.Id,
            ClienteId = _clienteActual.Id,
            Placa = _txtPlaca.Text,
            Marca = _txtMarca.Text,
            Modelo = _txtModelo.Text,
            Anio = (int)_nudAnio.Value,
            Color = _txtColor.Text,
            Activo = true
        };

        try
        {
            ServiciosApp.Clientes.GuardarVehiculo(vehiculo);
            CargarVehiculos();
            Mensajes.Info(this, "Mensaje.VehiculoGuardado", vehiculo.Descripcion);
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Baja lógica del vehículo seleccionado.</summary>
    private void DarDeBajaVehiculo()
    {
        if (_vehiculoActual.EsNueva || !Mensajes.Confirmar(this, "Mensaje.ConfirmarBajaVehiculo", _vehiculoActual.Descripcion))
        {
            return;
        }

        try
        {
            ServiciosApp.Clientes.DarDeBajaVehiculo(_vehiculoActual.Id);
            CargarVehiculos();
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }
}
