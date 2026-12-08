using System.ComponentModel;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.UI.Comun;

namespace TallerMecanico.UI.Formularios;

/// <summary>
/// Ventana principal: menú, selector de idioma, navegación lateral e indicadores del día.
/// Los módulos se abren como ventanas no modales para que el cambio de idioma se vea en
/// todas al mismo tiempo.
/// </summary>
[DesignerCategory("Code")]
public class FrmPrincipal : FormularioBase
{
    private readonly ToolStripComboBox _cmbIdioma = new() { Name = "cmbIdioma", DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly ToolStripStatusLabel _tslNegocio = new() { Name = "tslNegocioValor" };
    private readonly ToolStripStatusLabel _tslFechaHora = new() { Name = "tslFechaHoraValor", Spring = true, TextAlign = ContentAlignment.MiddleRight };
    private readonly System.Windows.Forms.Timer _tmrReloj = new() { Interval = 1000 };
    private readonly Label _lblNombreNegocio = new() { Name = "lblNombreNegocioValor", AutoSize = true, Font = Tema.FuenteTitulo, ForeColor = Tema.Primario };
    private readonly Label _lblHorarioValor = Ui.Valor("lblHorarioValor");
    private readonly Label _lblKpiPendientesValor = new() { Name = "lblKpiPendientesValor" };
    private readonly Label _lblKpiEnProcesoValor = new() { Name = "lblKpiEnProcesoValor" };
    private readonly Label _lblKpiRetrasadasValor = new() { Name = "lblKpiRetrasadasValor" };
    private readonly Label _lblKpiVentasHoyValor = new() { Name = "lblKpiVentasHoyValor" };
    private bool _cargandoIdioma;

    /// <summary>
    /// Construye la ventana principal.
    /// </summary>
    public FrmPrincipal()
    {
        Name = "FrmPrincipal";
        CerrarConEscape = false;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1000, 650);
        Size = new Size(1280, 800);
        ConstruirInterfaz();

        _tmrReloj.Tick += (_, _) => _tslFechaHora.Text = DateTime.Now.ToString("F");
        ServiciosApp.OrdenModificada += AlModificarOrden;
        ServiciosApp.Configuracion.ConfiguracionGuardada += AlGuardarConfiguracion;
    }

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _tmrReloj.Start();
        _tslFechaHora.Text = DateTime.Now.ToString("F");
        ActualizarIndicadores();
    }

    /// <summary>Evento de ciclo de vida: al volver a la ventana se refrescan los indicadores.</summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        ActualizarIndicadores();
    }

    /// <summary>Pide confirmación antes de salir.</summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && !Mensajes.Confirmar(this, "Mensaje.ConfirmarSalir"))
        {
            e.Cancel = true;
            return;
        }

        base.OnFormClosing(e);
    }

    /// <summary>Libera suscripciones a eventos estáticos.</summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _tmrReloj.Stop();
        _tmrReloj.Dispose();
        ServiciosApp.OrdenModificada -= AlModificarOrden;
        ServiciosApp.Configuracion.ConfiguracionGuardada -= AlGuardarConfiguracion;
        base.OnFormClosed(e);
    }

    /// <summary>Atajos de teclado globales de la ventana principal.</summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.F5:
                ActualizarIndicadores();
                e.Handled = true;
                break;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void AlTraducir()
    {
        // El selector de idioma no cambia su lista, solo la selección.
        _cargandoIdioma = true;
        _cmbIdioma.SelectedIndex = Localizador.IdiomasDisponibles.Keys.ToList().IndexOf(Localizador.IdiomaActual);
        _cargandoIdioma = false;
        ActualizarDatosNegocio();
        ActualizarIndicadores();
    }

    /// <summary>Construye menú, barras, navegación y panel de inicio.</summary>
    private void ConstruirInterfaz()
    {
        // ----- Menú -----
        var mnuPrincipal = new MenuStrip { Name = "mnuPrincipal" };
        var mnuArchivo = new ToolStripMenuItem { Name = "mnuArchivo" };
        mnuArchivo.DropDownItems.Add(CrearMenu("mnuConfiguracion", Keys.Control | Keys.Oemcomma, (_, _) => Abrir(() => new FrmConfiguracion())));
        mnuArchivo.DropDownItems.Add(new ToolStripSeparator());
        mnuArchivo.DropDownItems.Add(CrearMenu("mnuSalir", Keys.Alt | Keys.F4, (_, _) => Close()));

        var mnuModulos = new ToolStripMenuItem { Name = "mnuModulos" };
        mnuModulos.DropDownItems.Add(CrearMenu("mnuClientes", Keys.Control | Keys.D1, (_, _) => Abrir(() => new FrmClientes())));
        mnuModulos.DropDownItems.Add(CrearMenu("mnuNuevaOrden", Keys.Control | Keys.D2, (_, _) => AbrirNuevaOrden()));
        mnuModulos.DropDownItems.Add(CrearMenu("mnuTablero", Keys.Control | Keys.D3, (_, _) => Abrir(() => new FrmTablero())));
        mnuModulos.DropDownItems.Add(CrearMenu("mnuCatalogo", Keys.Control | Keys.D4, (_, _) => Abrir(() => new FrmCatalogo())));
        mnuModulos.DropDownItems.Add(CrearMenu("mnuTecnicos", Keys.Control | Keys.D5, (_, _) => Abrir(() => new FrmTecnicos())));

        var mnuArchivosCsv = new ToolStripMenuItem { Name = "mnuArchivosCsv" };
        mnuArchivosCsv.DropDownItems.Add(CrearMenu("mnuImportarCsv", Keys.Control | Keys.I, (_, _) => Abrir(() => new FrmImportarCsv())));
        mnuArchivosCsv.DropDownItems.Add(CrearMenu("mnuExportarReportes", Keys.Control | Keys.E, (_, _) => Abrir(() => new FrmReportes())));

        var mnuAyuda = new ToolStripMenuItem { Name = "mnuAyuda" };
        mnuAyuda.DropDownItems.Add(CrearMenu("mnuAtajos", Keys.F1, (_, _) => Mensajes.Info(this, "Mensaje.Atajos")));
        mnuAyuda.DropDownItems.Add(CrearMenu("mnuAcercaDe", Keys.None, (_, _) =>
            Mensajes.Info(this, "Mensaje.AcercaDe", Application.ProductVersion)));

        mnuPrincipal.Items.AddRange(new ToolStripItem[] { mnuArchivo, mnuModulos, mnuArchivosCsv, mnuAyuda });
        MainMenuStrip = mnuPrincipal;

        // ----- Barra de herramientas con selector de idioma -----
        var tlsPrincipal = new ToolStrip { Name = "tlsPrincipal", GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(6, 2, 6, 2) };
        foreach (var nombre in Localizador.IdiomasDisponibles.Values)
        {
            _cmbIdioma.Items.Add(nombre);
        }

        _cmbIdioma.SelectedIndexChanged += CmbIdioma_SelectedIndexChanged;
        tlsPrincipal.Items.Add(new ToolStripLabel { Name = "tslIdioma" });
        tlsPrincipal.Items.Add(_cmbIdioma);
        tlsPrincipal.Items.Add(new ToolStripSeparator());
        tlsPrincipal.Items.Add(new ToolStripButton { Name = "tsbActualizar", DisplayStyle = ToolStripItemDisplayStyle.Text });
        tlsPrincipal.Items[^1].Click += (_, _) => ActualizarIndicadores();

        // ----- Barra de estado -----
        var stsPrincipal = new StatusStrip { Name = "stsPrincipal" };
        stsPrincipal.Items.AddRange(new ToolStripItem[] { _tslNegocio, _tslFechaHora });

        // ----- Navegación lateral -----
        var flpNavegacion = new FlowLayoutPanel
        {
            Name = "flpNavegacion",
            Dock = DockStyle.Left,
            Width = 230,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Tema.Primario,
            Padding = new Padding(10, 16, 10, 10),
            AutoScroll = true
        };
        flpNavegacion.Controls.Add(BotonNavegacion("btnNavClientes", (_, _) => Abrir(() => new FrmClientes())));
        flpNavegacion.Controls.Add(BotonNavegacion("btnNavNuevaOrden", (_, _) => AbrirNuevaOrden()));
        flpNavegacion.Controls.Add(BotonNavegacion("btnNavTablero", (_, _) => Abrir(() => new FrmTablero())));
        flpNavegacion.Controls.Add(BotonNavegacion("btnNavCatalogo", (_, _) => Abrir(() => new FrmCatalogo())));
        flpNavegacion.Controls.Add(BotonNavegacion("btnNavTecnicos", (_, _) => Abrir(() => new FrmTecnicos())));
        flpNavegacion.Controls.Add(BotonNavegacion("btnNavImportar", (_, _) => Abrir(() => new FrmImportarCsv())));
        flpNavegacion.Controls.Add(BotonNavegacion("btnNavReportes", (_, _) => Abrir(() => new FrmReportes())));
        flpNavegacion.Controls.Add(BotonNavegacion("btnNavConfiguracion", (_, _) => Abrir(() => new FrmConfiguracion())));
        flpNavegacion.Controls.Add(BotonNavegacion("btnNavSalir", (_, _) => Close()));

        // ----- Panel de inicio -----
        var pnlInicio = new TableLayoutPanel
        {
            Name = "pnlInicio",
            Dock = DockStyle.Fill,
            Padding = new Padding(30),
            ColumnCount = 1,
            RowCount = 5
        };
        pnlInicio.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pnlInicio.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pnlInicio.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pnlInicio.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        pnlInicio.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var lblBienvenida = new Label { Name = "lblBienvenida", AutoSize = true, Font = Tema.FuenteSubtitulo, ForeColor = Tema.TextoSecundario };
        var flpHorario = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top };
        flpHorario.Controls.Add(Ui.Etiqueta("lblHorario"));
        flpHorario.Controls.Add(_lblHorarioValor);

        var flpIndicadores = new FlowLayoutPanel { Name = "flpIndicadores", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 20, 0, 0) };
        flpIndicadores.Controls.Add(Tarjeta("lblKpiPendientes", _lblKpiPendientesValor, Tema.ColorEstatus(EstatusOrden.Pendiente)));
        flpIndicadores.Controls.Add(Tarjeta("lblKpiEnProceso", _lblKpiEnProcesoValor, Tema.ColorEstatus(EstatusOrden.EnProceso)));
        flpIndicadores.Controls.Add(Tarjeta("lblKpiRetrasadas", _lblKpiRetrasadasValor, Tema.FilaRetrasada));
        flpIndicadores.Controls.Add(Tarjeta("lblKpiVentasHoy", _lblKpiVentasHoyValor, Tema.ColorEstatus(EstatusOrden.Finalizada)));

        var lblGuiaRapida = new Label
        {
            Name = "lblGuiaRapida",
            AutoSize = true,
            MaximumSize = new Size(900, 0),
            Padding = new Padding(0, 24, 0, 0),
            ForeColor = Tema.TextoSecundario
        };

        pnlInicio.Controls.Add(_lblNombreNegocio, 0, 0);
        pnlInicio.Controls.Add(lblBienvenida, 0, 1);
        pnlInicio.Controls.Add(flpHorario, 0, 2);
        pnlInicio.Controls.Add(flpIndicadores, 0, 3);
        pnlInicio.Controls.Add(lblGuiaRapida, 0, 4);

        // El orden de agregado define el acoplamiento (Fill primero, luego los bordes).
        Controls.Add(pnlInicio);
        Controls.Add(flpNavegacion);
        Controls.Add(tlsPrincipal);
        Controls.Add(mnuPrincipal);
        Controls.Add(stsPrincipal);
    }

    /// <summary>Crea un elemento de menú.</summary>
    /// <param name="nombre">Nombre / clave.</param>
    /// <param name="atajo">Atajo de teclado.</param>
    /// <param name="alHacerClic">Acción.</param>
    /// <returns>Elemento de menú.</returns>
    private static ToolStripMenuItem CrearMenu(string nombre, Keys atajo, EventHandler alHacerClic)
    {
        var elemento = new ToolStripMenuItem { Name = nombre };
        if (atajo != Keys.None)
        {
            elemento.ShortcutKeys = atajo;
        }

        elemento.Click += alHacerClic;
        return elemento;
    }

    /// <summary>Crea un botón de la barra lateral.</summary>
    /// <param name="nombre">Nombre / clave.</param>
    /// <param name="alHacerClic">Acción.</param>
    /// <returns>Botón.</returns>
    private static Button BotonNavegacion(string nombre, EventHandler alHacerClic)
    {
        var boton = new Button
        {
            Name = nombre,
            Width = 205,
            Height = 46,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Tema.Primario,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            Margin = new Padding(0, 0, 0, 6),
            Cursor = Cursors.Hand,
            Font = Tema.FuenteSubtitulo
        };
        boton.FlatAppearance.BorderSize = 0;
        boton.FlatAppearance.MouseOverBackColor = Tema.PrimarioClaro;
        boton.Click += alHacerClic;
        return boton;
    }

    /// <summary>Crea una tarjeta de indicador.</summary>
    /// <param name="nombreTitulo">Nombre de la etiqueta del título.</param>
    /// <param name="lblValor">Etiqueta del valor.</param>
    /// <param name="color">Color de fondo.</param>
    /// <returns>Panel de la tarjeta.</returns>
    private static Panel Tarjeta(string nombreTitulo, Label lblValor, Color color)
    {
        var tarjeta = new Panel { Width = 215, Height = 110, BackColor = color, Margin = new Padding(0, 0, 16, 16), Padding = new Padding(14) };
        var lblTitulo = new Label { Name = nombreTitulo, Dock = DockStyle.Top, Height = 26, ForeColor = Tema.TextoSecundario };
        lblValor.Dock = DockStyle.Fill;
        lblValor.Font = Tema.FuenteCifra;
        lblValor.TextAlign = ContentAlignment.MiddleLeft;
        tarjeta.Controls.Add(lblValor);
        tarjeta.Controls.Add(lblTitulo);
        return tarjeta;
    }

    /// <summary>
    /// Abre un módulo como ventana no modal. Si ya está abierto lo trae al frente.
    /// </summary>
    /// <typeparam name="T">Tipo del formulario.</typeparam>
    /// <param name="crear">Función que crea el formulario.</param>
    private void Abrir<T>(Func<T> crear) where T : Form
    {
        var existente = OwnedForms.OfType<T>().FirstOrDefault(f => !f.IsDisposed);
        if (existente is not null)
        {
            if (existente.WindowState == FormWindowState.Minimized)
            {
                existente.WindowState = FormWindowState.Normal;
            }

            existente.Activate();
            return;
        }

        try
        {
            var formulario = crear();
            formulario.Show(this);
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Abre el formulario de nueva orden (se pueden abrir varias).</summary>
    private void AbrirNuevaOrden()
    {
        try
        {
            new FrmOrden().Show(this);
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Cambia el idioma de toda la aplicación en tiempo real.</summary>
    /// <param name="sender">Origen.</param>
    /// <param name="e">Argumentos.</param>
    private void CmbIdioma_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_cargandoIdioma || _cmbIdioma.SelectedIndex < 0)
        {
            return;
        }

        var codigo = Localizador.IdiomasDisponibles.Keys.ElementAt(_cmbIdioma.SelectedIndex);
        Localizador.CambiarIdioma(codigo);
    }

    /// <summary>Muestra nombre comercial y horario.</summary>
    private void ActualizarDatosNegocio()
    {
        var config = ServiciosApp.Config;
        _lblNombreNegocio.Text = config.NombreComercial;
        _tslNegocio.Text = config.NombreComercial;
        _lblHorarioValor.Text = $"{DateTime.Today.Add(config.HoraApertura):t} - {DateTime.Today.Add(config.HoraCierre):t}";
    }

    /// <summary>Recalcula los indicadores del día consultando la base de datos.</summary>
    private void ActualizarIndicadores()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        try
        {
            var ahora = DateTime.Now;
            var activas = ServiciosApp.Ordenes.Obtener(new[] { EstatusOrden.Pendiente, EstatusOrden.EnProceso });
            _lblKpiPendientesValor.Text = activas.Count(o => o.Estatus == EstatusOrden.Pendiente).ToString();
            _lblKpiEnProcesoValor.Text = activas.Count(o => o.Estatus == EstatusOrden.EnProceso).ToString();
            _lblKpiRetrasadasValor.Text = activas.Count(o => o.EstaRetrasada(ahora)).ToString();
            var ventas = ServiciosApp.Reportes.ObtenerCorteCaja(DateTime.Today).Sum(r => r.Total);
            _lblKpiVentasHoyValor.Text = ServiciosApp.Moneda(ventas);
        }
        catch (Exception)
        {
            // Sin conexión: los indicadores muestran guiones, la app sigue funcionando.
            _lblKpiPendientesValor.Text = _lblKpiEnProcesoValor.Text = _lblKpiRetrasadasValor.Text = _lblKpiVentasHoyValor.Text = "—";
        }
    }

    /// <summary>Evento propio recibido cuando cambia una orden.</summary>
    /// <param name="sender">Origen.</param>
    /// <param name="e">Argumentos.</param>
    private void AlModificarOrden(object? sender, EventArgs e) => ActualizarIndicadores();

    /// <summary>Evento propio recibido cuando se guarda la configuración.</summary>
    /// <param name="sender">Origen.</param>
    /// <param name="e">Configuración nueva.</param>
    private void AlGuardarConfiguracion(object? sender, Dominio.Configuracion.ConfiguracionNegocio e)
    {
        ActualizarDatosNegocio();
        ActualizarIndicadores();
    }
}
