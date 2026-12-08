using System.ComponentModel;
using TallerMecanico.Datos;
using TallerMecanico.Dominio.Configuracion;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.UI.Comun;

namespace TallerMecanico.UI.Formularios;

/// <summary>
/// Fila editable de la tabla de descuentos por volumen (porcentaje en escala 0-100).
/// </summary>
public class NivelVolumenFila
{
    /// <summary>Cantidad mínima de piezas.</summary>
    public int CantidadMinima { get; set; }

    /// <summary>Porcentaje de descuento (0-100).</summary>
    public decimal Porcentaje { get; set; }
}

/// <summary>
/// Panel de configuración: edita los parámetros del negocio y los guarda en appsettings.json.
/// </summary>
[DesignerCategory("Code")]
public class FrmConfiguracion : FormularioBase
{
    private readonly TextBox _txtNombreComercial = Ui.Texto("txtNombreComercial");
    private readonly NumericUpDown _nudTasaImpuesto = Ui.Numero("nudTasaImpuesto", 0, 100, 2);
    private readonly DateTimePicker _dtpHoraApertura = Ui.Fecha("dtpHoraApertura", soloHora: true);
    private readonly DateTimePicker _dtpHoraCierre = Ui.Fecha("dtpHoraCierre", soloHora: true);
    private readonly ComboBox _cmbMoneda = Ui.Combo("cmbMoneda");
    private readonly ComboBox _cmbIdiomaDefecto = Ui.Combo("cmbIdiomaDefecto");
    private readonly TextBox _txtCadenaConexion = Ui.Texto("txtCadenaConexion", 500);
    private readonly Button _btnProbarConexion = Ui.Boton("btnProbarConexion");
    private readonly NumericUpDown _nudRecargoUrgente = Ui.Numero("nudRecargoUrgente", 0, 100, 2);
    private readonly NumericUpDown _nudRecargoFueraHorario = Ui.Numero("nudRecargoFueraHorario", 0, 100, 2);
    private readonly NumericUpDown _nudDescuentoMembresia = Ui.Numero("nudDescuentoMembresia", 0, 100, 2);
    private readonly NumericUpDown _nudCoberturaGarantia = Ui.Numero("nudCoberturaGarantia", 0, 100, 2);
    private readonly DataGridView _dgvNivelesVolumen = Ui.Tabla("dgvNivelesVolumen");
    private readonly BindingList<NivelVolumenFila> _niveles = new() { AllowNew = true, AllowRemove = true };
    private readonly Button _btnGuardar = Ui.Boton("btnGuardarConfiguracion", true);
    private readonly Button _btnRestaurar = Ui.Boton("btnRestaurarConfiguracion");
    private readonly Button _btnCancelar = Ui.Boton("btnCerrarVentana");

    /// <summary>
    /// Construye el formulario.
    /// </summary>
    public FrmConfiguracion()
    {
        Name = "FrmConfiguracion";
        Size = new Size(880, 640);
        MinimumSize = new Size(760, 560);
        ConstruirInterfaz();

        _btnGuardar.Click += (_, _) => Guardar();
        _btnRestaurar.Click += (_, _) => Restaurar();
        _btnCancelar.Click += (_, _) => Close();
        _btnProbarConexion.Click += (_, _) => ProbarConexion();
        _dgvNivelesVolumen.DataError += (_, e) =>
        {
            e.ThrowException = false;
            Mensajes.Advertencia(this, "Error.ValorNumerico");
        };
    }

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        MostrarConfiguracion(ServiciosApp.Config);
    }

    /// <inheritdoc />
    protected override void AlTraducir()
    {
        var idioma = _cmbIdiomaDefecto.SelectedItem is OpcionCombo<string> o ? o.Valor : ServiciosApp.Config.Idioma;
        Ui.LlenarOpciones(_cmbIdiomaDefecto, Localizador.IdiomasDisponibles.Select(p => new OpcionCombo<string>(p.Key, $"Idioma.{p.Key}")));
        Ui.SeleccionarOpcion(_cmbIdiomaDefecto, idioma);
    }

    /// <summary>Construye la distribución con pestañas.</summary>
    private void ConstruirInterfaz()
    {
        _cmbMoneda.DropDownStyle = ComboBoxStyle.DropDown;
        _cmbMoneda.Items.AddRange(new object[] { "MXN", "USD", "EUR" });
        _cmbMoneda.MaxLength = 5;
        _txtCadenaConexion.Multiline = true;
        _txtCadenaConexion.Height = 60;

        var tabGeneral = new TabPage { Name = "tabGeneral", Padding = new Padding(10), BackColor = Tema.Panel };
        var flpConexion = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        flpConexion.Controls.Add(_btnProbarConexion);
        tabGeneral.Controls.Add(Ui.RejillaCampos(
            (Ui.Etiqueta("lblNombreComercial"), _txtNombreComercial),
            (Ui.Etiqueta("lblTasaImpuesto"), _nudTasaImpuesto),
            (Ui.Etiqueta("lblHoraApertura"), _dtpHoraApertura),
            (Ui.Etiqueta("lblHoraCierre"), _dtpHoraCierre),
            (Ui.Etiqueta("lblMoneda"), _cmbMoneda),
            (Ui.Etiqueta("lblIdiomaDefecto"), _cmbIdiomaDefecto),
            (Ui.Etiqueta("lblCadenaConexion"), _txtCadenaConexion),
            (null, flpConexion)));

        var tabReglas = new TabPage { Name = "tabReglas", Padding = new Padding(10), BackColor = Tema.Panel };
        _dgvNivelesVolumen.ReadOnly = false;
        _dgvNivelesVolumen.AllowUserToAddRows = true;
        _dgvNivelesVolumen.AllowUserToDeleteRows = true;
        _dgvNivelesVolumen.SelectionMode = DataGridViewSelectionMode.CellSelect;
        Ui.Columna(_dgvNivelesVolumen, "colCantidadMinima", nameof(NivelVolumenFila.CantidadMinima), alinearDerecha: true);
        Ui.Columna(_dgvNivelesVolumen, "colPorcentaje", nameof(NivelVolumenFila.Porcentaje), formato: "0.##", alinearDerecha: true);
        _dgvNivelesVolumen.DataSource = _niveles;

        var lblNiveles = new Label { Name = "lblNivelesVolumen", Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4, 12, 0, 4) };
        var pnlNiveles = new Panel { Dock = DockStyle.Fill };
        pnlNiveles.Controls.Add(_dgvNivelesVolumen);
        pnlNiveles.Controls.Add(lblNiveles);
        tabReglas.Controls.Add(pnlNiveles);
        tabReglas.Controls.Add(Ui.RejillaCampos(
            (Ui.Etiqueta("lblRecargoUrgente"), _nudRecargoUrgente),
            (Ui.Etiqueta("lblRecargoFueraHorario"), _nudRecargoFueraHorario),
            (Ui.Etiqueta("lblDescuentoMembresia"), _nudDescuentoMembresia),
            (Ui.Etiqueta("lblCoberturaGarantia"), _nudCoberturaGarantia)));

        var tabConfiguracion = new TabControl { Name = "tabConfiguracion", Dock = DockStyle.Fill, Padding = new Point(14, 6) };
        tabConfiguracion.TabPages.Add(tabGeneral);
        tabConfiguracion.TabPages.Add(tabReglas);
        var pnlTabs = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
        pnlTabs.Controls.Add(tabConfiguracion);

        var barra = Ui.BarraBotones(_btnCancelar, _btnGuardar, _btnRestaurar);
        barra.Dock = DockStyle.Bottom;
        barra.FlowDirection = FlowDirection.RightToLeft;
        barra.Padding = new Padding(10);

        Controls.Add(pnlTabs);
        Controls.Add(barra);
        AcceptButton = _btnGuardar;
    }

    /// <summary>Carga la configuración en los controles (porcentajes en escala 0-100).</summary>
    /// <param name="config">Configuración.</param>
    private void MostrarConfiguracion(ConfiguracionNegocio config)
    {
        _txtNombreComercial.Text = config.NombreComercial;
        _nudTasaImpuesto.Value = config.TasaImpuesto * 100;
        _dtpHoraApertura.Value = DateTime.Today.Add(config.HoraApertura);
        _dtpHoraCierre.Value = DateTime.Today.Add(config.HoraCierre);
        _cmbMoneda.Text = config.Moneda;
        Ui.SeleccionarOpcion(_cmbIdiomaDefecto, config.Idioma);
        _txtCadenaConexion.Text = config.CadenaConexion;
        _nudRecargoUrgente.Value = config.ReglasPrecio.RecargoUrgente * 100;
        _nudRecargoFueraHorario.Value = config.ReglasPrecio.RecargoFueraHorario * 100;
        _nudDescuentoMembresia.Value = config.ReglasPrecio.DescuentoMembresia * 100;
        _nudCoberturaGarantia.Value = config.ReglasPrecio.CoberturaGarantia * 100;

        _niveles.Clear();
        foreach (var nivel in config.ReglasPrecio.DescuentosVolumen.OrderBy(n => n.CantidadMinima))
        {
            _niveles.Add(new NivelVolumenFila { CantidadMinima = nivel.CantidadMinima, Porcentaje = nivel.Porcentaje * 100 });
        }
    }

    /// <summary>Construye una configuración a partir de los controles.</summary>
    /// <returns>Configuración capturada.</returns>
    private ConfiguracionNegocio LeerConfiguracion() => new()
    {
        NombreComercial = _txtNombreComercial.Text.Trim(),
        TasaImpuesto = _nudTasaImpuesto.Value / 100,
        HoraApertura = new TimeSpan(_dtpHoraApertura.Value.Hour, _dtpHoraApertura.Value.Minute, 0),
        HoraCierre = new TimeSpan(_dtpHoraCierre.Value.Hour, _dtpHoraCierre.Value.Minute, 0),
        Moneda = _cmbMoneda.Text.Trim().ToUpperInvariant(),
        Idioma = Ui.ValorSeleccionado<string>(_cmbIdiomaDefecto) ?? "es",
        CadenaConexion = _txtCadenaConexion.Text.Trim(),
        ReglasPrecio = new ReglasPrecio
        {
            RecargoUrgente = _nudRecargoUrgente.Value / 100,
            RecargoFueraHorario = _nudRecargoFueraHorario.Value / 100,
            DescuentoMembresia = _nudDescuentoMembresia.Value / 100,
            CoberturaGarantia = _nudCoberturaGarantia.Value / 100,
            DescuentosVolumen = _niveles
                .Where(n => n.CantidadMinima > 0)
                .Select(n => new NivelDescuentoVolumen { CantidadMinima = n.CantidadMinima, Porcentaje = n.Porcentaje / 100 })
                .ToList()
        }
    };

    /// <summary>Guarda en appsettings.json.</summary>
    private void Guardar()
    {
        _dgvNivelesVolumen.EndEdit();
        var config = LeerConfiguracion();
        try
        {
            var cambioConexion = config.CadenaConexion != ServiciosApp.Config.CadenaConexion;
            if (cambioConexion && !InicializadorBaseDatos.ProbarConexion(config.CadenaConexion, out var error)
                && !Mensajes.Confirmar(this, "Mensaje.ConexionFallidaGuardar", error))
            {
                return;
            }

            ServiciosApp.Configuracion.Guardar(config);
            Mensajes.Info(this, "Mensaje.ConfiguracionGuardada", ServiciosApp.Configuracion.RutaArchivo);
            Close();
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Restaura los valores por defecto (sin guardar hasta confirmar).</summary>
    private void Restaurar()
    {
        if (Mensajes.Confirmar(this, "Mensaje.ConfirmarRestaurar"))
        {
            var predeterminada = new ConfiguracionNegocio { CadenaConexion = _txtCadenaConexion.Text.Trim() };
            MostrarConfiguracion(predeterminada);
        }
    }

    /// <summary>Prueba la cadena de conexión capturada.</summary>
    private void ProbarConexion()
    {
        Cursor = Cursors.WaitCursor;
        var exito = InicializadorBaseDatos.ProbarConexion(_txtCadenaConexion.Text.Trim(), out var error);
        Cursor = Cursors.Default;
        if (exito)
        {
            Mensajes.Info(this, "Mensaje.ConexionExitosa");
        }
        else
        {
            Mensajes.Error(this, "Mensaje.ConexionFallida", error);
        }
    }
}
