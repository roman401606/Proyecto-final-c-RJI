using System.ComponentModel;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Registros;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.UI.Comun;

namespace TallerMecanico.UI.Formularios;

/// <summary>
/// Captura y edición de una orden de servicio: cliente, vehículo, técnico, horario,
/// diagnóstico, servicios / refacciones y cálculo automático de importes.
/// </summary>
[DesignerCategory("Code")]
public class FrmOrden : FormularioBase
{
    private readonly int _ordenId;
    private readonly ComboBox _cmbCliente = Ui.Combo("cmbCliente");
    private readonly ComboBox _cmbVehiculo = Ui.Combo("cmbVehiculo");
    private readonly ComboBox _cmbTecnico = Ui.Combo("cmbTecnico");
    private readonly DateTimePicker _dtpFecha = Ui.Fecha("dtpFecha");
    private readonly DateTimePicker _dtpHoraInicio = Ui.Fecha("dtpHoraInicio", soloHora: true);
    private readonly DateTimePicker _dtpHoraFin = Ui.Fecha("dtpHoraFin", soloHora: true);
    private readonly ComboBox _cmbTipoServicio = Ui.Combo("cmbTipoServicio");
    private readonly Label _lblEstatusValor = Ui.Valor("lblEstatusOrdenValor", true);
    private readonly TextBox _txtDiagnostico = Ui.Texto("txtDiagnostico", 500);
    private readonly Button _btnVerificarAgenda = Ui.Boton("btnVerificarAgenda");
    private readonly Label _lblDisponibilidadValor = Ui.Valor("lblDisponibilidadValor", true);
    private readonly ComboBox _cmbItem = Ui.Combo("cmbItem");
    private readonly NumericUpDown _nudCantidad = Ui.Numero("nudCantidad", 1, 999);
    private readonly Button _btnAgregarItem = Ui.Boton("btnAgregarItem", true);
    private readonly Button _btnQuitarItem = Ui.Boton("btnQuitarItem");
    private readonly DataGridView _dgvDetalles = Ui.Tabla("dgvDetalles");
    private readonly Label _lblSubtotalValor = Ui.Valor("lblSubtotalValor");
    private readonly Label _lblDescuentoValor = Ui.Valor("lblDescuentoValor");
    private readonly Label _lblRecargoValor = Ui.Valor("lblRecargoValor");
    private readonly Label _lblImpuestoValor = Ui.Valor("lblImpuestoValor");
    private readonly Label _lblTotalValor = new() { Name = "lblTotalValor", AutoSize = true, Font = new Font("Segoe UI", 15F, FontStyle.Bold), ForeColor = Tema.Primario };
    private readonly Label _lblImpuesto = Ui.Etiqueta("lblImpuesto");
    private readonly ListBox _lstReglas = new() { Name = "lstReglas", Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None };
    private readonly Button _btnGuardarOrden = Ui.Boton("btnGuardarOrden", true);
    private readonly Button _btnCerrarOrden = Ui.Boton("btnCerrarVentana");
    private readonly BindingList<DetalleOrden> _detalles = new();

    private OrdenServicio _orden = new();
    private bool _cargando;
    private bool _soloLectura;

    /// <summary>
    /// Crea el formulario para una orden nueva (0) o existente.
    /// </summary>
    /// <param name="ordenId">Id de la orden a editar; 0 para una nueva.</param>
    public FrmOrden(int ordenId = 0)
    {
        _ordenId = ordenId;
        Name = "FrmOrden";
        Size = new Size(1250, 780);
        MinimumSize = new Size(1050, 680);
        ConstruirInterfaz();
        ConectarEventos();
    }

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        try
        {
            CargarCatalogos();
            if (_ordenId > 0)
            {
                CargarOrden(_ordenId);
            }
            else
            {
                PrepararNueva();
            }
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
            BeginInvoke(Close);
        }
    }

    /// <summary>Atajos: Ctrl+S guarda, Ctrl+Enter agrega el elemento, Supr quita el renglón.</summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.S)
        {
            Guardar();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.Enter)
        {
            AgregarItem();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void AlTraducir()
    {
        Text = _orden.EsNueva ? Localizador.T("FrmOrden") : Localizador.T("FrmOrden.Editar", _orden.Id);
        Ui.LlenarOpciones(_cmbTipoServicio, Ui.OpcionesEnum<TipoServicio>("Tipo"));
        _lblEstatusValor.Text = Localizador.T($"Estatus.{_orden.Estatus}");
        _lblDisponibilidadValor.Text = string.Empty;
        Recalcular();
    }

    /// <summary>Construye la distribución de controles.</summary>
    private void ConstruirInterfaz()
    {
        _txtDiagnostico.Multiline = true;
        _txtDiagnostico.Height = 80;
        _txtDiagnostico.ScrollBars = ScrollBars.Vertical;

        // Datos generales
        var grpDatosOrden = Ui.Grupo("grpDatosOrden", DockStyle.Top);
        grpDatosOrden.AutoSize = true;
        var flpHorario = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 5, Margin = Padding.Empty };
        flpHorario.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        flpHorario.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        flpHorario.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        flpHorario.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        flpHorario.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        flpHorario.Controls.Add(_dtpFecha, 0, 0);
        flpHorario.Controls.Add(Ui.Etiqueta("lblHoraInicio"), 1, 0);
        flpHorario.Controls.Add(_dtpHoraInicio, 2, 0);
        flpHorario.Controls.Add(Ui.Etiqueta("lblHoraFin"), 3, 0);
        flpHorario.Controls.Add(_dtpHoraFin, 4, 0);

        var flpAgenda = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
        flpAgenda.Controls.Add(_btnVerificarAgenda);
        flpAgenda.Controls.Add(_lblDisponibilidadValor);

        grpDatosOrden.Controls.Add(Ui.RejillaCampos(
            (Ui.Etiqueta("lblCliente"), _cmbCliente),
            (Ui.Etiqueta("lblVehiculo"), _cmbVehiculo),
            (Ui.Etiqueta("lblTecnico"), _cmbTecnico),
            (Ui.Etiqueta("lblFecha"), flpHorario),
            (Ui.Etiqueta("lblTipoServicio"), _cmbTipoServicio),
            (Ui.Etiqueta("lblEstatusOrden"), _lblEstatusValor),
            (Ui.Etiqueta("lblDiagnostico"), _txtDiagnostico),
            (null, flpAgenda)));
        Ui.NormalizarHijos(grpDatosOrden);

        // Detalles
        var grpDetalles = Ui.Grupo("grpDetalles");
        var tlpAgregar = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 5 };
        tlpAgregar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tlpAgregar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpAgregar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
        tlpAgregar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpAgregar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpAgregar.Controls.Add(_cmbItem, 0, 0);
        tlpAgregar.Controls.Add(Ui.Etiqueta("lblCantidad"), 1, 0);
        tlpAgregar.Controls.Add(_nudCantidad, 2, 0);
        tlpAgregar.Controls.Add(_btnAgregarItem, 3, 0);
        tlpAgregar.Controls.Add(_btnQuitarItem, 4, 0);

        Ui.Columna(_dgvDetalles, "colCodigo", nameof(DetalleOrden.Codigo), 60);
        Ui.Columna(_dgvDetalles, "colDescripcion", nameof(DetalleOrden.Descripcion), 170);
        Ui.Columna(_dgvDetalles, "colTipoItem", nameof(DetalleOrden.Tipo), 60);
        Ui.Columna(_dgvDetalles, "colCantidad", nameof(DetalleOrden.Cantidad), 45, alinearDerecha: true);
        Ui.Columna(_dgvDetalles, "colPrecio", nameof(DetalleOrden.PrecioUnitario), 65, "N2", true);
        Ui.Columna(_dgvDetalles, "colImporte", nameof(DetalleOrden.Importe), 70, "N2", true);
        _dgvDetalles.DataSource = _detalles;

        var pnlDetalles = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };
        pnlDetalles.Controls.Add(_dgvDetalles);
        grpDetalles.Controls.Add(pnlDetalles);
        grpDetalles.Controls.Add(tlpAgregar);
        Ui.NormalizarHijos(grpDetalles);

        var pnlIzquierdo = new Panel { Dock = DockStyle.Fill };
        pnlIzquierdo.Controls.Add(grpDetalles);
        pnlIzquierdo.Controls.Add(grpDatosOrden);

        // Resumen de costos
        var grpResumen = Ui.Grupo("grpResumen");
        var rejillaTotales = Ui.RejillaCampos(
            (Ui.Etiqueta("lblSubtotal"), _lblSubtotalValor),
            (Ui.Etiqueta("lblDescuento"), _lblDescuentoValor),
            (Ui.Etiqueta("lblRecargo"), _lblRecargoValor),
            (_lblImpuesto, _lblImpuestoValor),
            (Ui.Etiqueta("lblTotal"), _lblTotalValor));
        var lblReglas = new Label { Name = "lblReglasAplicadas", Dock = DockStyle.Top, Height = 30, Padding = new Padding(4, 10, 0, 0) };
        var pnlReglas = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        pnlReglas.Controls.Add(_lstReglas);
        pnlReglas.Controls.Add(lblReglas);
        grpResumen.Controls.Add(pnlReglas);
        grpResumen.Controls.Add(rejillaTotales);
        Ui.NormalizarHijos(grpResumen);

        var tlpPrincipal = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(6) };
        tlpPrincipal.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
        tlpPrincipal.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        tlpPrincipal.Controls.Add(pnlIzquierdo, 0, 0);
        tlpPrincipal.Controls.Add(grpResumen, 1, 0);

        var barraInferior = Ui.BarraBotones(_btnGuardarOrden, _btnCerrarOrden);
        barraInferior.Dock = DockStyle.Bottom;
        barraInferior.FlowDirection = FlowDirection.RightToLeft;
        barraInferior.Padding = new Padding(10);

        Controls.Add(tlpPrincipal);
        Controls.Add(barraInferior);
        AcceptButton = null; // Enter se usa dentro del diagnóstico multilínea
    }

    /// <summary>Conecta eventos de controles.</summary>
    private void ConectarEventos()
    {
        _cmbCliente.SelectedIndexChanged += (_, _) =>
        {
            if (_cargando)
            {
                return;
            }

            CargarVehiculosCliente();
            Recalcular();
        };
        _cmbTipoServicio.SelectedIndexChanged += (_, _) => Recalcular();
        _cmbTecnico.SelectedIndexChanged += (_, _) => _lblDisponibilidadValor.Text = string.Empty;
        _dtpFecha.ValueChanged += (_, _) => AlCambiarHorario();
        _dtpHoraInicio.ValueChanged += (_, _) => AlCambiarHorario();
        _dtpHoraFin.ValueChanged += (_, _) => AlCambiarHorario();
        _detalles.ListChanged += (_, _) => Recalcular();
        _btnAgregarItem.Click += (_, _) => AgregarItem();
        _btnQuitarItem.Click += (_, _) => QuitarItem();
        _btnVerificarAgenda.Click += (_, _) => VerificarAgenda(mostrarMensaje: true);
        _btnGuardarOrden.Click += (_, _) => Guardar();
        _btnCerrarOrden.Click += (_, _) => Close();
        _dgvDetalles.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete)
            {
                QuitarItem();
                e.Handled = true;
            }
        };
        _dgvDetalles.CellFormatting += (_, e) =>
        {
            if (e.ColumnIndex == _dgvDetalles.Columns["colTipoItem"]!.Index && e.Value is TipoItem tipo)
            {
                e.Value = Localizador.T($"TipoItem.{tipo}");
                e.FormattingApplied = true;
            }
        };
        _cmbItem.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                AgregarItem();
                e.SuppressKeyPress = true;
            }
        };
    }

    /// <summary>Llena clientes, técnicos y catálogo.</summary>
    private void CargarCatalogos()
    {
        _cargando = true;
        _cmbCliente.DataSource = ServiciosApp.Clientes.ObtenerActivos();
        _cmbTecnico.DataSource = ServiciosApp.Catalogo.ObtenerTecnicos();
        _cmbItem.DataSource = ServiciosApp.Catalogo.ObtenerActivos();
        _cargando = false;
    }

    /// <summary>Valores iniciales de una orden nueva: siguiente hora en punto, duración 1 h.</summary>
    private void PrepararNueva()
    {
        _orden = new OrdenServicio();
        var inicio = DateTime.Today.AddHours(DateTime.Now.Hour + 1);
        _dtpFecha.Value = inicio.Date;
        _dtpHoraInicio.Value = inicio;
        _dtpHoraFin.Value = inicio.AddHours(1);
        Ui.SeleccionarOpcion(_cmbTipoServicio, TipoServicio.Estandar);
        CargarVehiculosCliente();
        AplicarIdioma();
    }

    /// <summary>Carga una orden existente.</summary>
    /// <param name="id">Id de la orden.</param>
    private void CargarOrden(int id)
    {
        _orden = ServiciosApp.Ordenes.ObtenerPorId(id) ?? throw new Dominio.Excepciones.ReglaNegocioException("Error.OrdenNoExiste", id);
        _cargando = true;

        // Si el cliente o técnico están inactivos se agregan para poder mostrar la orden.
        AsegurarEnLista(_cmbCliente, _orden.ClienteId, () => ServiciosApp.Clientes.ObtenerPorId(_orden.ClienteId));
        AsegurarEnLista<Tecnico>(_cmbTecnico, _orden.TecnicoId,
            () => ServiciosApp.Catalogo.ObtenerTecnicos(true).FirstOrDefault(t => t.Id == _orden.TecnicoId));
        Ui.SeleccionarPorId(_cmbCliente, _orden.ClienteId);
        _cargando = false;
        CargarVehiculosCliente(incluirInactivos: true);
        Ui.SeleccionarPorId(_cmbVehiculo, _orden.VehiculoId);
        Ui.SeleccionarPorId(_cmbTecnico, _orden.TecnicoId);

        _dtpFecha.Value = _orden.FechaInicio.Date;
        _dtpHoraInicio.Value = _orden.FechaInicio;
        _dtpHoraFin.Value = _orden.FechaFin;
        _txtDiagnostico.Text = _orden.Diagnostico;
        Ui.SeleccionarOpcion(_cmbTipoServicio, _orden.TipoServicio);

        _detalles.RaiseListChangedEvents = false;
        _detalles.Clear();
        foreach (var detalle in _orden.Detalles)
        {
            _detalles.Add(detalle);
        }

        _detalles.RaiseListChangedEvents = true;
        _detalles.ResetBindings();

        _soloLectura = !_orden.EstaActiva;
        if (_soloLectura)
        {
            foreach (var control in new Control[] { _cmbCliente, _cmbVehiculo, _cmbTecnico, _dtpFecha, _dtpHoraInicio, _dtpHoraFin,
                         _cmbTipoServicio, _cmbItem, _nudCantidad, _btnAgregarItem, _btnQuitarItem, _btnGuardarOrden, _btnVerificarAgenda })
            {
                control.Enabled = false;
            }

            _txtDiagnostico.ReadOnly = true;
        }

        AplicarIdioma();
    }

    /// <summary>Si el elemento no está en la lista (inactivo), lo agrega.</summary>
    /// <typeparam name="T">Tipo de entidad.</typeparam>
    /// <param name="combo">ComboBox enlazado a List&lt;T&gt;.</param>
    /// <param name="id">Id buscado.</param>
    /// <param name="obtener">Función para obtener la entidad.</param>
    private static void AsegurarEnLista<T>(ComboBox combo, int id, Func<T?> obtener) where T : EntidadBase
    {
        if (combo.DataSource is not List<T> lista || lista.Any(e => e.Id == id))
        {
            return;
        }

        var entidad = obtener();
        if (entidad is not null)
        {
            lista.Add(entidad);
            combo.DataSource = null;
            combo.DataSource = lista;
        }
    }

    /// <summary>Llena los vehículos del cliente seleccionado.</summary>
    /// <param name="incluirInactivos">Incluir vehículos dados de baja.</param>
    private void CargarVehiculosCliente(bool incluirInactivos = false)
    {
        if (_cmbCliente.SelectedItem is not Cliente cliente)
        {
            _cmbVehiculo.DataSource = null;
            return;
        }

        try
        {
            _cmbVehiculo.DataSource = ServiciosApp.Clientes.ObtenerVehiculos(cliente.Id, incluirInactivos);
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Cuando cambia el horario se limpia el resultado de agenda y se recalcula.</summary>
    private void AlCambiarHorario()
    {
        _lblDisponibilidadValor.Text = string.Empty;
        Recalcular();
    }

    /// <summary>Agrega el elemento seleccionado (si ya existe suma la cantidad).</summary>
    private void AgregarItem()
    {
        if (_soloLectura || _cmbItem.SelectedItem is not ItemCatalogo item)
        {
            return;
        }

        var cantidad = (int)_nudCantidad.Value;
        var existente = _detalles.FirstOrDefault(d => d.ItemCatalogoId == item.Id);
        if (existente is not null)
        {
            existente.Cantidad += cantidad;
            _detalles.ResetItem(_detalles.IndexOf(existente));
        }
        else
        {
            _detalles.Add(DetalleOrden.DesdeCatalogo(item, cantidad));
        }

        if (item.Tipo == TipoItem.Refaccion && item.Existencia < (existente?.Cantidad ?? cantidad))
        {
            Mensajes.Advertencia(this, "Mensaje.ExistenciaInsuficiente", item.Descripcion, item.Existencia);
        }

        _nudCantidad.Value = 1;
        _cmbItem.Focus();
    }

    /// <summary>Quita el renglón seleccionado.</summary>
    private void QuitarItem()
    {
        if (!_soloLectura && _dgvDetalles.CurrentRow?.DataBoundItem is DetalleOrden detalle)
        {
            _detalles.Remove(detalle);
        }
    }

    /// <summary>Copia los datos de los controles a un objeto orden.</summary>
    /// <returns>Orden con los datos capturados.</returns>
    private OrdenServicio LeerOrden()
    {
        var fecha = _dtpFecha.Value.Date;
        var cliente = _cmbCliente.SelectedItem as Cliente;
        return new OrdenServicio
        {
            Id = _orden.Id,
            ClienteId = cliente?.Id ?? 0,
            ClienteEsMiembro = cliente?.EsMiembro ?? false,
            VehiculoId = (_cmbVehiculo.SelectedItem as Vehiculo)?.Id ?? 0,
            TecnicoId = (_cmbTecnico.SelectedItem as Tecnico)?.Id ?? 0,
            FechaInicio = fecha.Add(SoloHorasMinutos(_dtpHoraInicio.Value)),
            FechaFin = fecha.Add(SoloHorasMinutos(_dtpHoraFin.Value)),
            Diagnostico = _txtDiagnostico.Text,
            TipoServicio = Ui.ValorSeleccionado<TipoServicio>(_cmbTipoServicio),
            Estatus = _orden.Estatus,
            FechaCreacion = _orden.FechaCreacion,
            Detalles = _detalles.ToList()
        };
    }

    /// <summary>Obtiene solo horas y minutos de un valor (sin segundos ni milisegundos).</summary>
    /// <param name="valor">Fecha y hora.</param>
    /// <returns>Hora del día truncada al minuto.</returns>
    private static TimeSpan SoloHorasMinutos(DateTime valor) => new(valor.Hour, valor.Minute, 0);

    /// <summary>Recalcula y muestra los importes con el motor polimórfico.</summary>
    private void Recalcular()
    {
        if (_cargando || !IsHandleCreated)
        {
            return;
        }

        var orden = LeerOrden();
        ResultadoCalculo resultado;
        if (_soloLectura)
        {
            // Una orden cerrada muestra los importes guardados, no se recalcula.
            resultado = new ResultadoCalculo(_orden.Subtotal, _orden.Descuento, _orden.Recargo, _orden.Impuesto, _orden.Total,
                ServiciosApp.Ordenes.Calcular(orden).ReglasAplicadas);
        }
        else
        {
            resultado = ServiciosApp.Ordenes.Calcular(orden);
        }

        _lblSubtotalValor.Text = ServiciosApp.Moneda(resultado.Subtotal);
        _lblDescuentoValor.Text = ServiciosApp.Moneda(-resultado.Descuento);
        _lblRecargoValor.Text = ServiciosApp.Moneda(resultado.Recargo);
        _lblImpuestoValor.Text = ServiciosApp.Moneda(resultado.Impuesto);
        _lblTotalValor.Text = ServiciosApp.Moneda(resultado.Total);
        _lblImpuesto.Text = Localizador.T("lblImpuesto", (ServiciosApp.Config.TasaImpuesto * 100).ToString("0.##"));

        _lstReglas.Items.Clear();
        foreach (var regla in resultado.ReglasAplicadas)
        {
            _lstReglas.Items.Add($"{Localizador.T(regla.Clave)}: {ServiciosApp.Moneda(regla.Monto)}");
        }

        if (_lstReglas.Items.Count == 0)
        {
            _lstReglas.Items.Add(Localizador.T("Regla.Ninguna"));
        }
    }

    /// <summary>Ejecuta el algoritmo de no-solapamiento y muestra el resultado.</summary>
    /// <param name="mostrarMensaje">Si muestra un cuadro de diálogo con el resultado.</param>
    /// <returns><c>true</c> si el técnico está disponible.</returns>
    private bool VerificarAgenda(bool mostrarMensaje)
    {
        var orden = LeerOrden();
        try
        {
            var resultado = ServiciosApp.Ordenes.Agenda.VerificarDisponibilidad(orden.TecnicoId, orden.FechaInicio, orden.FechaFin, orden.Id);
            if (resultado.Disponible)
            {
                _lblDisponibilidadValor.ForeColor = Color.SeaGreen;
                _lblDisponibilidadValor.Text = Localizador.T(resultado.FueraDeHorario ? "Agenda.DisponibleFueraHorario" : "Agenda.Disponible");
            }
            else
            {
                var cita = resultado.Conflictos[0];
                _lblDisponibilidadValor.ForeColor = Tema.Peligro;
                _lblDisponibilidadValor.Text = Localizador.T("Agenda.Ocupado", resultado.Conflictos.Count);
                if (mostrarMensaje)
                {
                    Mensajes.Advertencia(this, "Error.Traslape", cita.OrdenId, cita.ClienteNombre,
                        cita.Intervalo.Inicio.ToString("HH:mm"), cita.Intervalo.Fin.ToString("HH:mm"));
                }
            }

            return resultado.Disponible;
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
            return false;
        }
    }

    /// <summary>Guarda la orden (el gestor valida, verifica agenda y calcula).</summary>
    private void Guardar()
    {
        if (_soloLectura)
        {
            return;
        }

        var orden = LeerOrden();
        if (ServiciosApp.Config.EstaFueraDeHorario(orden.FechaInicio, orden.FechaFin)
            && orden.TipoServicio != TipoServicio.Garantia
            && !Mensajes.Confirmar(this, "Mensaje.ConfirmarFueraHorario"))
        {
            return;
        }

        try
        {
            var esNueva = orden.EsNueva;
            var id = ServiciosApp.Ordenes.Guardar(orden);
            Mensajes.Info(this, esNueva ? "Mensaje.OrdenCreada" : "Mensaje.OrdenActualizada", id, ServiciosApp.Moneda(orden.Total));
            Close();
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }
}
