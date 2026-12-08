using System.ComponentModel;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Registros;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.UI.Comun;

namespace TallerMecanico.UI.Formularios;

/// <summary>
/// Reportes exportables a CSV: órdenes de servicio cerradas (rango de fechas) y corte de caja
/// del día.
/// </summary>
[DesignerCategory("Code")]
public class FrmReportes : FormularioBase
{
    private readonly RadioButton _rdbOrdenesCerradas = new() { Name = "rdbOrdenesCerradas", AutoSize = true, Checked = true, Margin = new Padding(3, 6, 12, 3) };
    private readonly RadioButton _rdbCorteCaja = new() { Name = "rdbCorteCaja", AutoSize = true, Margin = new Padding(3, 6, 12, 3) };
    private readonly DateTimePicker _dtpDesde = Ui.Fecha("dtpDesde");
    private readonly DateTimePicker _dtpHasta = Ui.Fecha("dtpHasta");
    private readonly Label _lblHasta = Ui.Etiqueta("lblHasta");
    private readonly Label _lblDesde = Ui.Etiqueta("lblDesde");
    private readonly Button _btnConsultar = Ui.Boton("btnConsultar", true);
    private readonly Button _btnExportarCsv = Ui.Boton("btnExportarCsv");
    private readonly DataGridView _dgvReporte = Ui.Tabla("dgvReporte");
    private readonly Label _lblTotalReporteValor = Ui.Valor("lblTotalReporteValor", true);
    private List<OrdenServicio> _ordenes = new();
    private List<RenglonCorteCaja> _corte = new();

    /// <summary>
    /// Construye el formulario.
    /// </summary>
    public FrmReportes()
    {
        Name = "FrmReportes";
        Size = new Size(1150, 680);
        MinimumSize = new Size(900, 520);
        ConstruirInterfaz();

        _rdbOrdenesCerradas.CheckedChanged += (_, _) => CambiarTipoReporte();
        _btnConsultar.Click += (_, _) => Consultar();
        _btnExportarCsv.Click += (_, _) => Exportar();
        _dgvReporte.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _dgvReporte.Columns[e.ColumnIndex].Name == "colTipo")
            {
                var tipo = _dgvReporte.Rows[e.RowIndex].DataBoundItem switch
                {
                    OrdenServicio o => o.TipoServicio.ToString(),
                    RenglonCorteCaja r => r.TipoServicio.ToString(),
                    _ => null
                };
                if (tipo is not null)
                {
                    e.Value = Localizador.T($"Tipo.{tipo}");
                    e.FormattingApplied = true;
                }
            }
        };
    }

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _dtpDesde.Value = DateTime.Today.AddDays(-7);
        _dtpHasta.Value = DateTime.Today;
        CambiarTipoReporte();
    }

    /// <summary>F5 consulta, Ctrl+E exporta.</summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5)
        {
            Consultar();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.E)
        {
            Exportar();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void AlTraducir()
    {
        _lblDesde.Text = Localizador.T(_rdbCorteCaja.Checked ? "lblFechaCorte" : "lblDesde");
        MostrarTotal();
    }

    /// <summary>Construye la distribución de controles.</summary>
    private void ConstruirInterfaz()
    {
        var tlpFiltros = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 9, Padding = new Padding(8) };
        for (var i = 0; i < 9; i++)
        {
            tlpFiltros.ColumnStyles.Add(new ColumnStyle(i is 4 or 6 ? SizeType.Absolute : SizeType.AutoSize, 150));
        }

        tlpFiltros.Controls.Add(Ui.Etiqueta("lblTipoReporte"), 0, 0);
        tlpFiltros.Controls.Add(_rdbOrdenesCerradas, 1, 0);
        tlpFiltros.Controls.Add(_rdbCorteCaja, 2, 0);
        tlpFiltros.Controls.Add(_lblDesde, 3, 0);
        tlpFiltros.Controls.Add(_dtpDesde, 4, 0);
        tlpFiltros.Controls.Add(_lblHasta, 5, 0);
        tlpFiltros.Controls.Add(_dtpHasta, 6, 0);
        tlpFiltros.Controls.Add(_btnConsultar, 7, 0);
        tlpFiltros.Controls.Add(_btnExportarCsv, 8, 0);

        var pnlTabla = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        pnlTabla.Controls.Add(_dgvReporte);
        var pnlTotal = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
        pnlTotal.Controls.Add(_lblTotalReporteValor);

        Controls.Add(pnlTabla);
        Controls.Add(pnlTotal);
        Controls.Add(tlpFiltros);
    }

    /// <summary>Cambia las columnas y filtros según el tipo de reporte.</summary>
    private void CambiarTipoReporte()
    {
        var esCorte = _rdbCorteCaja.Checked;
        _dtpHasta.Visible = _lblHasta.Visible = !esCorte;
        if (esCorte)
        {
            _dtpDesde.Value = DateTime.Today;
        }

        _dgvReporte.DataSource = null;
        _dgvReporte.Columns.Clear();
        if (esCorte)
        {
            Ui.Columna(_dgvReporte, "colTipo", nameof(RenglonCorteCaja.TipoServicio), 80);
            Ui.Columna(_dgvReporte, "colOrdenes", nameof(RenglonCorteCaja.NumeroOrdenes), 50, alinearDerecha: true);
            Ui.Columna(_dgvReporte, "colSubtotal", nameof(RenglonCorteCaja.Subtotal), 70, "N2", true);
            Ui.Columna(_dgvReporte, "colDescuento", nameof(RenglonCorteCaja.Descuento), 70, "N2", true);
            Ui.Columna(_dgvReporte, "colRecargo", nameof(RenglonCorteCaja.Recargo), 70, "N2", true);
            Ui.Columna(_dgvReporte, "colImpuesto", nameof(RenglonCorteCaja.Impuesto), 70, "N2", true);
            Ui.Columna(_dgvReporte, "colTotal", nameof(RenglonCorteCaja.Total), 70, "N2", true);
        }
        else
        {
            Ui.Columna(_dgvReporte, "colFolio", nameof(OrdenServicio.Id), 35);
            Ui.Columna(_dgvReporte, "colFechaCierre", nameof(OrdenServicio.FechaCierre), 80, "g");
            Ui.Columna(_dgvReporte, "colCliente", nameof(OrdenServicio.ClienteNombre), 110);
            Ui.Columna(_dgvReporte, "colVehiculo", nameof(OrdenServicio.VehiculoDescripcion), 130);
            Ui.Columna(_dgvReporte, "colTipo", nameof(OrdenServicio.TipoServicio), 60);
            Ui.Columna(_dgvReporte, "colSubtotal", nameof(OrdenServicio.Subtotal), 60, "N2", true);
            Ui.Columna(_dgvReporte, "colImpuesto", nameof(OrdenServicio.Impuesto), 60, "N2", true);
            Ui.Columna(_dgvReporte, "colTotal", nameof(OrdenServicio.Total), 60, "N2", true);
        }

        _ordenes.Clear();
        _corte.Clear();
        AplicarIdioma();
        Consultar();
    }

    /// <summary>Consulta el reporte seleccionado.</summary>
    private void Consultar()
    {
        if (!IsHandleCreated)
        {
            return;
        }

        try
        {
            if (_rdbCorteCaja.Checked)
            {
                _corte = ServiciosApp.Reportes.ObtenerCorteCaja(_dtpDesde.Value);
                _dgvReporte.DataSource = _corte.ToList();
            }
            else
            {
                _ordenes = ServiciosApp.Reportes.ObtenerOrdenesCerradas(_dtpDesde.Value, _dtpHasta.Value);
                _dgvReporte.DataSource = _ordenes.ToList();
            }

            MostrarTotal();
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Muestra la suma total del reporte.</summary>
    private void MostrarTotal()
    {
        var (registros, total) = _rdbCorteCaja.Checked
            ? (_corte.Sum(r => r.NumeroOrdenes), _corte.Sum(r => r.Total))
            : (_ordenes.Count, _ordenes.Sum(o => o.Total));
        _lblTotalReporteValor.Text = Localizador.T("Reporte.Total", registros, ServiciosApp.Moneda(total));
    }

    /// <summary>Exporta el reporte a CSV.</summary>
    private void Exportar()
    {
        var esCorte = _rdbCorteCaja.Checked;
        using var dialogo = new SaveFileDialog
        {
            Filter = Localizador.T("Filtro.Csv"),
            FileName = esCorte
                ? $"corte_caja_{_dtpDesde.Value:yyyyMMdd}.csv"
                : $"ordenes_cerradas_{_dtpDesde.Value:yyyyMMdd}_{_dtpHasta.Value:yyyyMMdd}.csv"
        };

        try
        {
            if ((esCorte ? _corte.Count : _ordenes.Count) == 0)
            {
                throw new Dominio.Excepciones.ReglaNegocioException("Error.SinDatosExportar");
            }

            if (dialogo.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            if (esCorte)
            {
                ServiciosApp.Reportes.ExportarCorteCaja(_corte, _dtpDesde.Value, ServiciosApp.Config.NombreComercial, dialogo.FileName, Localizador.T);
            }
            else
            {
                ServiciosApp.Reportes.ExportarOrdenesCerradas(_ordenes, dialogo.FileName, Localizador.T);
            }

            Mensajes.Info(this, "Mensaje.ArchivoExportado", dialogo.FileName);
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }
}
