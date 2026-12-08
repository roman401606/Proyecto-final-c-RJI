using System.ComponentModel;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.Servicios.Negocio;
using TallerMecanico.UI.Comun;

namespace TallerMecanico.UI.Formularios;

/// <summary>
/// Tablero de auditoría e inspección visual: órdenes con código de colores por estatus y
/// urgencia, panel lateral de detalle que se actualiza al seleccionar una fila y acciones
/// para cambiar el estatus.
/// </summary>
[DesignerCategory("Code")]
public class FrmTablero : FormularioBase
{
    /// <summary>Valor especial del filtro: solo órdenes activas.</summary>
    private const int FiltroActivas = -1;

    /// <summary>Valor especial del filtro: todas las órdenes.</summary>
    private const int FiltroTodas = -2;

    private readonly ComboBox _cmbFiltroEstatus = Ui.Combo("cmbFiltroEstatus");
    private readonly TextBox _txtBuscarOrden = Ui.Texto("txtBuscarOrden");
    private readonly CheckBox _chkAutoActualizar = Ui.Casilla("chkAutoActualizar");
    private readonly Button _btnNuevaOrden = Ui.Boton("btnNuevaOrden", true);
    private readonly Button _btnActualizar = Ui.Boton("btnActualizar");
    private readonly DataGridView _dgvOrdenes = Ui.Tabla("dgvOrdenes");
    private readonly Label _lblDetalleTituloValor = new() { Name = "lblDetalleTituloValor", Dock = DockStyle.Top, Height = 40, Font = Tema.FuenteTitulo, ForeColor = Tema.Primario };
    private readonly Label _lblDetClienteValor = Ui.Valor("lblDetClienteValor", true);
    private readonly Label _lblDetVehiculoValor = Ui.Valor("lblDetVehiculoValor");
    private readonly Label _lblDetTecnicoValor = Ui.Valor("lblDetTecnicoValor");
    private readonly Label _lblDetHorarioValor = Ui.Valor("lblDetHorarioValor");
    private readonly Label _lblDetTipoValor = Ui.Valor("lblDetTipoValor");
    private readonly Label _lblDetEstatusValor = Ui.Valor("lblDetEstatusValor", true);
    private readonly Label _lblDetDiagnosticoValor = Ui.Valor("lblDetDiagnosticoValor");
    private readonly Label _lblDetTotalValor = new() { Name = "lblDetTotalValor", AutoSize = true, Font = Tema.FuenteSubtitulo, ForeColor = Tema.Primario };
    private readonly DataGridView _dgvDetalleItems = Ui.Tabla("dgvDetalleItems");
    private readonly Button _btnEditarOrden = Ui.Boton("btnEditarOrden");
    private readonly Button _btnIniciarOrden = Ui.Boton("btnIniciarOrden", true);
    private readonly Button _btnFinalizarOrden = Ui.Boton("btnFinalizarOrden", true);
    private readonly Button _btnCancelarOrden = Ui.Boton("btnCancelarOrden");
    private readonly Label _lblConteoValor = Ui.Valor("lblConteoValor");
    private readonly System.Windows.Forms.Timer _tmrActualizar = new() { Interval = 60_000 };

    private List<OrdenServicio> _ordenes = new();
    private OrdenServicio? _ordenSeleccionada;

    /// <summary>
    /// Construye el tablero.
    /// </summary>
    public FrmTablero()
    {
        Name = "FrmTablero";
        Size = new Size(1350, 800);
        MinimumSize = new Size(1100, 650);
        ConstruirInterfaz();
        ConectarEventos();
        ServiciosApp.OrdenModificada += AlModificarOrden;
    }

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _chkAutoActualizar.Checked = true;
        CargarOrdenes();
    }

    /// <inheritdoc />
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ServiciosApp.OrdenModificada -= AlModificarOrden;
        _tmrActualizar.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>Atajos: F5 recarga, Ctrl+N nueva orden, Enter edita.</summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5)
        {
            CargarOrdenes();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.N)
        {
            new FrmOrden().Show(Owner);
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void AlTraducir()
    {
        Ui.LlenarOpciones(_cmbFiltroEstatus, new[]
        {
            new OpcionCombo<int>(FiltroActivas, "Filtro.Activas"),
            new OpcionCombo<int>(FiltroTodas, "Filtro.Todas")
        }.Concat(Enum.GetValues<EstatusOrden>().Select(s => new OpcionCombo<int>((int)s, $"Estatus.{s}"))));
        MostrarDetalle();
        ActualizarConteo();
    }

    /// <summary>Construye la distribución de controles.</summary>
    private void ConstruirInterfaz()
    {
        // Barra de filtros
        var tlpFiltros = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 7, Padding = new Padding(8) };
        tlpFiltros.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpFiltros.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));
        tlpFiltros.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpFiltros.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tlpFiltros.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpFiltros.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpFiltros.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpFiltros.Controls.Add(Ui.Etiqueta("lblFiltroEstatus"), 0, 0);
        tlpFiltros.Controls.Add(_cmbFiltroEstatus, 1, 0);
        tlpFiltros.Controls.Add(Ui.Etiqueta("lblBuscarOrden"), 2, 0);
        tlpFiltros.Controls.Add(_txtBuscarOrden, 3, 0);
        tlpFiltros.Controls.Add(_chkAutoActualizar, 4, 0);
        tlpFiltros.Controls.Add(_btnActualizar, 5, 0);
        tlpFiltros.Controls.Add(_btnNuevaOrden, 6, 0);

        // Tabla de órdenes
        Ui.Columna(_dgvOrdenes, "colFolio", nameof(OrdenServicio.Id), 48).AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        Ui.Columna(_dgvOrdenes, "colInicio", nameof(OrdenServicio.FechaInicio), 100, "dd/MM HH:mm").AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        Ui.Columna(_dgvOrdenes, "colFin", nameof(OrdenServicio.FechaFin), 45, "HH:mm").AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        Ui.Columna(_dgvOrdenes, "colCliente", nameof(OrdenServicio.ClienteNombre), 110);
        Ui.Columna(_dgvOrdenes, "colVehiculo", nameof(OrdenServicio.VehiculoDescripcion), 115);
        Ui.Columna(_dgvOrdenes, "colTecnico", nameof(OrdenServicio.TecnicoNombre), 90);
        Ui.Columna(_dgvOrdenes, "colTipo", nameof(OrdenServicio.TipoServicio), 60);
        Ui.Columna(_dgvOrdenes, "colEstatus", nameof(OrdenServicio.Estatus), 80).AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;
        Ui.Columna(_dgvOrdenes, "colTotal", nameof(OrdenServicio.Total), 65, "N2", true).AutoSizeMode = DataGridViewAutoSizeColumnMode.AllCells;

        // Leyenda de colores
        var flpLeyenda = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        flpLeyenda.Controls.Add(Ui.Etiqueta("lblLeyenda"));
        flpLeyenda.Controls.Add(Chip("lblLeyendaPendiente", Tema.ColorEstatus(EstatusOrden.Pendiente)));
        flpLeyenda.Controls.Add(Chip("lblLeyendaEnProceso", Tema.ColorEstatus(EstatusOrden.EnProceso)));
        flpLeyenda.Controls.Add(Chip("lblLeyendaFinalizada", Tema.ColorEstatus(EstatusOrden.Finalizada)));
        flpLeyenda.Controls.Add(Chip("lblLeyendaCancelada", Tema.ColorEstatus(EstatusOrden.Cancelada)));
        flpLeyenda.Controls.Add(Chip("lblLeyendaRetrasada", Tema.FilaRetrasada));
        var chipUrgente = Chip("lblLeyendaUrgente", Color.White);
        chipUrgente.ForeColor = Tema.Peligro;
        chipUrgente.Font = Tema.FuenteNegrita;
        flpLeyenda.Controls.Add(chipUrgente);
        flpLeyenda.Controls.Add(_lblConteoValor);

        var pnlTabla = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 0, 0) };
        pnlTabla.Controls.Add(_dgvOrdenes);
        pnlTabla.Controls.Add(flpLeyenda);

        // Panel lateral de detalle
        var pnlDetalle = new Panel { Name = "pnlDetalle", Dock = DockStyle.Fill, BackColor = Tema.Panel, Padding = new Padding(14) };
        _lblDetDiagnosticoValor.MaximumSize = new Size(380, 0);
        var rejilla = Ui.RejillaCampos(
            (Ui.Etiqueta("lblDetCliente"), _lblDetClienteValor),
            (Ui.Etiqueta("lblDetVehiculo"), _lblDetVehiculoValor),
            (Ui.Etiqueta("lblDetTecnico"), _lblDetTecnicoValor),
            (Ui.Etiqueta("lblDetHorario"), _lblDetHorarioValor),
            (Ui.Etiqueta("lblDetTipo"), _lblDetTipoValor),
            (Ui.Etiqueta("lblDetEstatus"), _lblDetEstatusValor),
            (Ui.Etiqueta("lblDetDiagnostico"), _lblDetDiagnosticoValor),
            (Ui.Etiqueta("lblDetTotal"), _lblDetTotalValor));

        Ui.Columna(_dgvDetalleItems, "colDescripcion", nameof(DetalleOrden.Descripcion), 150);
        Ui.Columna(_dgvDetalleItems, "colCantidad", nameof(DetalleOrden.Cantidad), 40, alinearDerecha: true);
        Ui.Columna(_dgvDetalleItems, "colImporte", nameof(DetalleOrden.Importe), 70, "N2", true);

        var barraAcciones = Ui.BarraBotones(_btnIniciarOrden, _btnFinalizarOrden, _btnCancelarOrden, _btnEditarOrden);
        barraAcciones.Dock = DockStyle.Bottom;
        pnlDetalle.Controls.Add(_dgvDetalleItems);
        pnlDetalle.Controls.Add(rejilla);
        pnlDetalle.Controls.Add(_lblDetalleTituloValor);
        pnlDetalle.Controls.Add(barraAcciones);

        var spcTablero = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 6, FixedPanel = FixedPanel.Panel2 };
        spcTablero.Panel1.Controls.Add(pnlTabla);
        spcTablero.Panel2.Controls.Add(pnlDetalle);
        Controls.Add(spcTablero);
        Controls.Add(tlpFiltros);

        // El tamaño mínimo del panel se aplica al cargar: antes el SplitContainer aún no tiene ancho
        // y asignarlo lanzaría una excepción.
        Load += (_, _) =>
        {
            spcTablero.SplitterDistance = Math.Max(400, spcTablero.Width - 470);
            spcTablero.Panel2MinSize = 380;
        };
    }

    /// <summary>Crea una etiqueta de color para la leyenda.</summary>
    /// <param name="nombre">Nombre / clave.</param>
    /// <param name="color">Color de fondo.</param>
    /// <returns>Etiqueta.</returns>
    private static Label Chip(string nombre, Color color) => new()
    {
        Name = nombre,
        AutoSize = true,
        BackColor = color,
        Padding = new Padding(8, 3, 8, 3),
        Margin = new Padding(4, 4, 4, 4),
        BorderStyle = BorderStyle.FixedSingle
    };

    /// <summary>Conecta eventos.</summary>
    private void ConectarEventos()
    {
        _cmbFiltroEstatus.SelectedIndexChanged += (_, _) => CargarOrdenes();
        _txtBuscarOrden.TextChanged += (_, _) => AplicarFiltroTexto();
        _chkAutoActualizar.CheckedChanged += (_, _) => _tmrActualizar.Enabled = _chkAutoActualizar.Checked;
        _tmrActualizar.Tick += (_, _) => CargarOrdenes();
        _btnActualizar.Click += (_, _) => CargarOrdenes();
        _btnNuevaOrden.Click += (_, _) => new FrmOrden().Show(Owner);
        _btnEditarOrden.Click += (_, _) => EditarSeleccionada();
        _btnIniciarOrden.Click += (_, _) => CambiarEstatus(EstatusOrden.EnProceso);
        _btnFinalizarOrden.Click += (_, _) => CambiarEstatus(EstatusOrden.Finalizada);
        _btnCancelarOrden.Click += (_, _) => CambiarEstatus(EstatusOrden.Cancelada);

        // Eventos de tabla: selección → panel de detalle; doble clic / Enter → editar.
        // CurrentCellChanged se dispara cuando la fila actual ya cambió (SelectionChanged puede
        // dispararse antes y mostrar la orden anterior).
        _dgvOrdenes.CurrentCellChanged += (_, _) => DiferirSiHayHandle(SeleccionarOrden);
        _dgvOrdenes.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
            {
                EditarSeleccionada();
            }
        };
        _dgvOrdenes.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                EditarSeleccionada();
                e.Handled = true;
            }
        };
        _dgvOrdenes.CellFormatting += DgvOrdenes_CellFormatting;
    }

    /// <summary>
    /// Código de colores: fondo según estatus, rojo si está retrasada y texto rojo en negrita
    /// si es urgente. También traduce los valores de enumeraciones.
    /// </summary>
    /// <param name="sender">Tabla.</param>
    /// <param name="e">Argumentos de formato.</param>
    private void DgvOrdenes_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _dgvOrdenes.Rows[e.RowIndex].DataBoundItem is not OrdenServicio orden || e.CellStyle is null)
        {
            return;
        }

        e.CellStyle.BackColor = orden.EstaRetrasada(DateTime.Now) ? Tema.FilaRetrasada : Tema.ColorEstatus(orden.Estatus);
        e.CellStyle.SelectionBackColor = Tema.PrimarioClaro;

        var columna = _dgvOrdenes.Columns[e.ColumnIndex].Name;
        if (columna == "colEstatus")
        {
            e.Value = Localizador.T($"Estatus.{orden.Estatus}");
            e.FormattingApplied = true;
        }
        else if (columna == "colTipo")
        {
            e.Value = Localizador.T($"Tipo.{orden.TipoServicio}");
            e.FormattingApplied = true;
            if (orden.TipoServicio == TipoServicio.Urgente)
            {
                e.CellStyle.ForeColor = Tema.Peligro;
                e.CellStyle.Font = Tema.FuenteNegrita;
            }
        }
    }

    /// <summary>Consulta las órdenes según el filtro de estatus.</summary>
    private void CargarOrdenes()
    {
        if (_cmbFiltroEstatus.SelectedItem is not OpcionCombo<int> filtro)
        {
            return;
        }

        try
        {
            IEnumerable<EstatusOrden>? estatus = filtro.Valor switch
            {
                FiltroActivas => new[] { EstatusOrden.Pendiente, EstatusOrden.EnProceso },
                FiltroTodas => null,
                _ => new[] { (EstatusOrden)filtro.Valor }
            };
            _ordenes = ServiciosApp.Ordenes.Obtener(estatus);
            AplicarFiltroTexto();
        }
        catch (Exception ex)
        {
            _chkAutoActualizar.Checked = false;
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Filtra en memoria por folio, cliente, vehículo o técnico (LINQ sobre la colección).</summary>
    private void AplicarFiltroTexto()
    {
        var idSeleccionado = _ordenSeleccionada?.Id ?? 0;
        var texto = _txtBuscarOrden.Text.Trim();
        var filtradas = string.IsNullOrEmpty(texto)
            ? _ordenes
            : _ordenes.Where(o =>
                    o.Id.ToString() == texto
                    || o.ClienteNombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase)
                    || o.VehiculoDescripcion.Contains(texto, StringComparison.CurrentCultureIgnoreCase)
                    || o.TecnicoNombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase))
                .ToList();

        _dgvOrdenes.DataSource = filtradas;
        var indice = filtradas.FindIndex(o => o.Id == idSeleccionado);
        if (indice >= 0)
        {
            _dgvOrdenes.CurrentCell = _dgvOrdenes.Rows[indice].Cells[0];
        }

        SeleccionarOrden();
        ActualizarConteo();
    }

    /// <summary>Muestra el número de órdenes visibles.</summary>
    private void ActualizarConteo() =>
        _lblConteoValor.Text = Localizador.T("Tablero.Conteo", _dgvOrdenes.Rows.Count);

    /// <summary>Carga el detalle de la orden seleccionada (incluye renglones).</summary>
    private void SeleccionarOrden()
    {
        if (_dgvOrdenes.CurrentRow?.DataBoundItem is not OrdenServicio fila)
        {
            _ordenSeleccionada = null;
            MostrarDetalle();
            return;
        }

        if (_ordenSeleccionada?.Id == fila.Id && _ordenSeleccionada.Estatus == fila.Estatus && _ordenSeleccionada.Detalles.Count > 0)
        {
            return;
        }

        try
        {
            _ordenSeleccionada = ServiciosApp.Ordenes.ObtenerPorId(fila.Id) ?? fila;
        }
        catch (Exception ex)
        {
            _ordenSeleccionada = fila;
            Mensajes.MostrarExcepcion(this, ex);
        }

        MostrarDetalle();
    }

    /// <summary>Muestra los datos de la orden seleccionada en el panel lateral.</summary>
    private void MostrarDetalle()
    {
        var orden = _ordenSeleccionada;
        var hayOrden = orden is not null;
        _btnEditarOrden.Enabled = hayOrden;
        _btnIniciarOrden.Enabled = orden?.PuedeCambiarA(EstatusOrden.EnProceso) == true && orden.Estatus == EstatusOrden.Pendiente;
        _btnFinalizarOrden.Enabled = orden?.PuedeCambiarA(EstatusOrden.Finalizada) == true;
        _btnCancelarOrden.Enabled = orden?.PuedeCambiarA(EstatusOrden.Cancelada) == true;

        if (orden is null)
        {
            _lblDetalleTituloValor.Text = Localizador.T("Tablero.SinSeleccion");
            foreach (var etiqueta in new[] { _lblDetClienteValor, _lblDetVehiculoValor, _lblDetTecnicoValor, _lblDetHorarioValor,
                         _lblDetTipoValor, _lblDetEstatusValor, _lblDetDiagnosticoValor, _lblDetTotalValor })
            {
                etiqueta.Text = "—";
            }

            _dgvDetalleItems.DataSource = null;
            return;
        }

        _lblDetalleTituloValor.Text = Localizador.T("Tablero.Folio", orden.Id);
        _lblDetClienteValor.Text = orden.ClienteNombre + (orden.ClienteEsMiembro ? $" ★ {Localizador.T("Cliente.Miembro")}" : string.Empty);
        _lblDetVehiculoValor.Text = orden.VehiculoDescripcion;
        _lblDetTecnicoValor.Text = orden.TecnicoNombre;
        _lblDetHorarioValor.Text = $"{orden.FechaInicio:g} - {orden.FechaFin:t}";
        _lblDetTipoValor.Text = Localizador.T($"Tipo.{orden.TipoServicio}");
        _lblDetTipoValor.ForeColor = orden.TipoServicio == TipoServicio.Urgente ? Tema.Peligro : SystemColors.ControlText;
        _lblDetEstatusValor.Text = Localizador.T($"Estatus.{orden.Estatus}")
                                   + (orden.EstaRetrasada(DateTime.Now) ? $" ({Localizador.T("Tablero.Retrasada")})" : string.Empty);
        _lblDetEstatusValor.BackColor = orden.EstaRetrasada(DateTime.Now) ? Tema.FilaRetrasada : Tema.ColorEstatus(orden.Estatus);
        _lblDetDiagnosticoValor.Text = orden.Diagnostico;
        _lblDetTotalValor.Text = ServiciosApp.Moneda(orden.Total);
        _dgvDetalleItems.DataSource = orden.Detalles.ToList();
    }

    /// <summary>Abre la orden seleccionada para editarla (o consultarla si está cerrada).</summary>
    private void EditarSeleccionada()
    {
        if (_ordenSeleccionada is not null)
        {
            new FrmOrden(_ordenSeleccionada.Id).Show(Owner);
        }
    }

    /// <summary>Cambia el estatus de la orden seleccionada pidiendo confirmación.</summary>
    /// <param name="nuevo">Estatus destino.</param>
    private void CambiarEstatus(EstatusOrden nuevo)
    {
        if (_ordenSeleccionada is null)
        {
            return;
        }

        var clave = nuevo switch
        {
            EstatusOrden.Finalizada => "Mensaje.ConfirmarFinalizar",
            EstatusOrden.Cancelada => "Mensaje.ConfirmarCancelar",
            _ => "Mensaje.ConfirmarIniciar"
        };
        if (!Mensajes.Confirmar(this, clave, _ordenSeleccionada.Id, ServiciosApp.Moneda(_ordenSeleccionada.Total)))
        {
            return;
        }

        try
        {
            ServiciosApp.Ordenes.CambiarEstatus(_ordenSeleccionada, nuevo);
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Evento propio: otra ventana modificó una orden, se recarga el tablero.</summary>
    /// <param name="sender">Origen.</param>
    /// <param name="e">Argumentos con la orden.</param>
    private void AlModificarOrden(object? sender, OrdenEventArgs e)
    {
        if (!IsDisposed)
        {
            _ordenSeleccionada = null;
            if (_dgvOrdenes.CurrentRow?.DataBoundItem is OrdenServicio actual && actual.Id == e.Orden.Id)
            {
                _ordenSeleccionada = new OrdenServicio { Id = e.Orden.Id };
            }

            CargarOrdenes();
        }
    }
}
