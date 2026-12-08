using System.ComponentModel;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Dominio.Registros;
using TallerMecanico.Servicios.Csv;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.UI.Comun;

namespace TallerMecanico.UI.Formularios;

/// <summary>
/// Importación masiva del catálogo desde CSV: vista previa auditada (acción por fila),
/// bitácora de errores por número de línea y sincronización transaccional con SQL Server.
/// Acepta arrastrar y soltar el archivo sobre la ventana.
/// </summary>
[DesignerCategory("Code")]
public class FrmImportarCsv : FormularioBase
{
    private readonly TextBox _txtRutaArchivo = Ui.Texto("txtRutaArchivo", 260);
    private readonly Button _btnSeleccionarArchivo = Ui.Boton("btnSeleccionarArchivo", true);
    private readonly Button _btnAnalizar = Ui.Boton("btnAnalizar");
    private readonly DataGridView _dgvVistaPrevia = Ui.Tabla("dgvVistaPrevia");
    private readonly DataGridView _dgvBitacora = Ui.Tabla("dgvBitacora");
    private readonly TabPage _tabVistaPrevia = new() { Name = "tabVistaPrevia", Padding = new Padding(4) };
    private readonly TabPage _tabBitacora = new() { Name = "tabBitacora", Padding = new Padding(4) };
    private readonly Label _lblResumenValor = Ui.Valor("lblResumenValor", true);
    private readonly Button _btnExportarBitacora = Ui.Boton("btnExportarBitacora");
    private readonly Button _btnSincronizar = Ui.Boton("btnSincronizar", true);
    private readonly Button _btnCerrar = Ui.Boton("btnCerrarVentana");
    private ResultadoAnalisisCsv? _analisis;

    /// <summary>
    /// Construye el formulario.
    /// </summary>
    public FrmImportarCsv()
    {
        Name = "FrmImportarCsv";
        Size = new Size(1200, 720);
        MinimumSize = new Size(950, 560);
        AllowDrop = true;
        ConstruirInterfaz();
        ConectarEventos();
        ActualizarBotones();
    }

    /// <inheritdoc />
    protected override void AlTraducir()
    {
        _tabVistaPrevia.Text = Localizador.T("tabVistaPrevia", _analisis?.Filas.Count ?? 0);
        _tabBitacora.Text = Localizador.T("tabBitacora", _analisis?.Errores.Count ?? 0);
        MostrarResumen();
    }

    /// <summary>Construye la distribución de controles.</summary>
    private void ConstruirInterfaz()
    {
        _txtRutaArchivo.ReadOnly = true;
        var tlpArchivo = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4, Padding = new Padding(8) };
        tlpArchivo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpArchivo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tlpArchivo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpArchivo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpArchivo.Controls.Add(Ui.Etiqueta("lblArchivo"), 0, 0);
        tlpArchivo.Controls.Add(_txtRutaArchivo, 1, 0);
        tlpArchivo.Controls.Add(_btnSeleccionarArchivo, 2, 0);
        tlpArchivo.Controls.Add(_btnAnalizar, 3, 0);
        var lblFormato = new Label { Name = "lblFormatoCsv", Dock = DockStyle.Top, AutoSize = false, Height = 46, Padding = new Padding(12, 0, 12, 6), ForeColor = Tema.TextoSecundario };

        Ui.Columna(_dgvVistaPrevia, "colLinea", nameof(FilaImportacion.NumeroLinea), 30, alinearDerecha: true);
        Ui.Columna(_dgvVistaPrevia, "colCodigo", nameof(FilaImportacion.Codigo), 60);
        Ui.Columna(_dgvVistaPrevia, "colDescripcion", nameof(FilaImportacion.Descripcion), 170);
        Ui.Columna(_dgvVistaPrevia, "colTipoItem", nameof(FilaImportacion.Tipo), 55);
        Ui.Columna(_dgvVistaPrevia, "colPrecio", nameof(FilaImportacion.Precio), 55, "N2", true);
        Ui.Columna(_dgvVistaPrevia, "colPrecioAnterior", nameof(FilaImportacion.PrecioAnterior), 60, "N2", true);
        Ui.Columna(_dgvVistaPrevia, "colExistencia", nameof(FilaImportacion.Existencia), 45, alinearDerecha: true);
        Ui.Columna(_dgvVistaPrevia, "colAccion", nameof(FilaImportacion.Accion), 70);

        Ui.Columna(_dgvBitacora, "colLinea", nameof(ErrorImportacion.NumeroLinea), 25, alinearDerecha: true);
        Ui.Columna(_dgvBitacora, "colNivel", nameof(ErrorImportacion.EsAdvertencia), 40);
        Ui.Columna(_dgvBitacora, "colMensaje", nameof(ErrorImportacion.Clave), 150);
        Ui.Columna(_dgvBitacora, "colContenido", nameof(ErrorImportacion.Contenido), 150);

        _tabVistaPrevia.Controls.Add(_dgvVistaPrevia);
        _tabBitacora.Controls.Add(_dgvBitacora);
        var tabResultados = new TabControl { Name = "tabResultados", Dock = DockStyle.Fill, Padding = new Point(12, 6) };
        tabResultados.TabPages.Add(_tabVistaPrevia);
        tabResultados.TabPages.Add(_tabBitacora);
        var pnlTabs = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 8, 0) };
        pnlTabs.Controls.Add(tabResultados);

        var tlpInferior = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, ColumnCount = 2, Padding = new Padding(8) };
        tlpInferior.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tlpInferior.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpInferior.Controls.Add(_lblResumenValor, 0, 0);
        var barraInferior = Ui.BarraBotones(_btnExportarBitacora, _btnSincronizar, _btnCerrar);
        barraInferior.WrapContents = false;
        tlpInferior.Controls.Add(barraInferior, 1, 0);

        Controls.Add(pnlTabs);
        Controls.Add(tlpInferior);
        Controls.Add(lblFormato);
        Controls.Add(tlpArchivo);
    }

    /// <summary>Conecta eventos (incluye arrastrar y soltar).</summary>
    private void ConectarEventos()
    {
        _btnSeleccionarArchivo.Click += (_, _) => SeleccionarArchivo();
        _btnAnalizar.Click += (_, _) => Analizar();
        _btnSincronizar.Click += (_, _) => Sincronizar();
        _btnExportarBitacora.Click += (_, _) => ExportarBitacora();
        _btnCerrar.Click += (_, _) => Close();

        DragEnter += (_, e) =>
        {
            var archivos = e.Data?.GetData(DataFormats.FileDrop) as string[];
            e.Effect = archivos is { Length: 1 } && archivos[0].EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
        };
        DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } archivos)
            {
                _txtRutaArchivo.Text = archivos[0];
                Analizar();
            }
        };

        _dgvVistaPrevia.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || _dgvVistaPrevia.Rows[e.RowIndex].DataBoundItem is not FilaImportacion fila || e.CellStyle is null)
            {
                return;
            }

            e.CellStyle.BackColor = Tema.ColorAccion(fila.Accion);
            switch (_dgvVistaPrevia.Columns[e.ColumnIndex].Name)
            {
                case "colAccion":
                    e.Value = Localizador.T($"Accion.{fila.Accion}");
                    e.FormattingApplied = true;
                    break;
                case "colTipoItem":
                    e.Value = Localizador.T($"TipoItem.{fila.Tipo}");
                    e.FormattingApplied = true;
                    break;
            }
        };

        _dgvBitacora.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || _dgvBitacora.Rows[e.RowIndex].DataBoundItem is not ErrorImportacion error || e.CellStyle is null)
            {
                return;
            }

            e.CellStyle.ForeColor = error.EsAdvertencia ? Color.DarkOrange : Tema.Peligro;
            switch (_dgvBitacora.Columns[e.ColumnIndex].Name)
            {
                case "colNivel":
                    e.Value = Localizador.T(error.EsAdvertencia ? "Csv.Advertencia" : "Csv.Error");
                    e.FormattingApplied = true;
                    break;
                case "colMensaje":
                    e.Value = Localizador.T(error.Clave, error.Detalle);
                    e.FormattingApplied = true;
                    break;
            }
        };
    }

    /// <summary>Abre el diálogo para elegir el archivo CSV.</summary>
    private void SeleccionarArchivo()
    {
        using var dialogo = new OpenFileDialog
        {
            Filter = Localizador.T("Filtro.Csv"),
            Title = Localizador.T("btnSeleccionarArchivo"),
            InitialDirectory = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "ejemplos"))
                ? Path.Combine(AppContext.BaseDirectory, "ejemplos")
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (dialogo.ShowDialog(this) == DialogResult.OK)
        {
            _txtRutaArchivo.Text = dialogo.FileName;
            Analizar();
        }
    }

    /// <summary>Ejecuta el algoritmo de auditoría y muestra la vista previa.</summary>
    /// <param name="avisarErrores">Si muestra el aviso de filas descartadas.</param>
    private void Analizar(bool avisarErrores = true)
    {
        if (string.IsNullOrWhiteSpace(_txtRutaArchivo.Text))
        {
            Mensajes.Advertencia(this, "Error.SeleccioneArchivo");
            return;
        }

        try
        {
            Cursor = Cursors.WaitCursor;
            _analisis = ServiciosApp.Importador.AnalizarArchivo(_txtRutaArchivo.Text);
            _dgvVistaPrevia.DataSource = _analisis.Filas.ToList();
            _dgvBitacora.DataSource = _analisis.Errores.ToList();
            AlTraducir();
            if (avisarErrores && _analisis.Descartadas > 0)
            {
                Mensajes.Advertencia(this, "Mensaje.CsvConErrores", _analisis.Descartadas);
            }
        }
        catch (Exception ex)
        {
            _analisis = null;
            Mensajes.MostrarExcepcion(this, ex);
        }
        finally
        {
            Cursor = Cursors.Default;
            ActualizarBotones();
        }
    }

    /// <summary>Muestra el resumen del análisis.</summary>
    private void MostrarResumen()
    {
        _lblResumenValor.Text = _analisis is null
            ? Localizador.T("Csv.SinAnalisis")
            : Localizador.T("Csv.Resumen", _analisis.LineasLeidas, _analisis.PorInsertar, _analisis.PorActualizar,
                _analisis.SinCambios, _analisis.Descartadas);
    }

    /// <summary>Habilita botones según el estado.</summary>
    private void ActualizarBotones()
    {
        _btnAnalizar.Enabled = !string.IsNullOrWhiteSpace(_txtRutaArchivo.Text);
        _btnSincronizar.Enabled = _analisis is not null && _analisis.Filas.Any(f => f.Accion != AccionImportacion.SinCambios);
        _btnExportarBitacora.Enabled = _analisis is { Errores.Count: > 0 };
    }

    /// <summary>Sincroniza con SQL Server en una transacción.</summary>
    private void Sincronizar()
    {
        if (_analisis is null || !Mensajes.Confirmar(this, "Mensaje.ConfirmarSincronizar", _analisis.PorInsertar, _analisis.PorActualizar))
        {
            return;
        }

        try
        {
            var resultado = ServiciosApp.Importador.Sincronizar(_analisis, _txtRutaArchivo.Text);
            ServiciosApp.NotificarCatalogoActualizado(this);
            Mensajes.Info(this, "Mensaje.SincronizacionExitosa", resultado.Insertados, resultado.Actualizados);
            Analizar(avisarErrores: false); // se vuelve a auditar: ahora todo debe quedar "sin cambios"
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Guarda la bitácora de errores en un CSV.</summary>
    private void ExportarBitacora()
    {
        if (_analisis is null)
        {
            return;
        }

        using var dialogo = new SaveFileDialog
        {
            Filter = Localizador.T("Filtro.Csv"),
            FileName = $"bitacora_importacion_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };
        if (dialogo.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            ExportadorCsv.ExportarBitacora(_analisis.Errores, dialogo.FileName, (clave, detalle) => Localizador.T(clave, detalle), Localizador.T);
            Mensajes.Info(this, "Mensaje.ArchivoExportado", dialogo.FileName);
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }
}
