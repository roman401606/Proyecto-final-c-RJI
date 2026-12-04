using System.ComponentModel;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Dominio.Enumeraciones;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.UI.Comun;

namespace TallerMecanico.UI.Formularios;

/// <summary>
/// Módulo de catálogo de servicios y refacciones (CRUD con baja lógica y acceso a la
/// importación CSV).
/// </summary>
[DesignerCategory("Code")]
public class FrmCatalogo : FormularioBase
{
    /// <summary>Existencia mínima antes de resaltar una refacción en naranja.</summary>
    private const int ExistenciaMinima = 5;

    private readonly TextBox _txtBuscar = Ui.Texto("txtBuscarCatalogo");
    private readonly CheckBox _chkMostrarInactivos = Ui.Casilla("chkMostrarInactivos");
    private readonly Button _btnImportarCsv = Ui.Boton("btnImportarCsv");
    private readonly DataGridView _dgvCatalogo = Ui.Tabla("dgvCatalogo");
    private readonly TextBox _txtCodigo = Ui.Texto("txtCodigo", 20);
    private readonly TextBox _txtDescripcion = Ui.Texto("txtDescripcion", 150);
    private readonly ComboBox _cmbTipoItem = Ui.Combo("cmbTipoItem");
    private readonly NumericUpDown _nudPrecio = Ui.Numero("nudPrecio", 0, 9_999_999, 2);
    private readonly NumericUpDown _nudExistencia = Ui.Numero("nudExistencia", 0, 999_999);
    private readonly Button _btnNuevoItem = Ui.Boton("btnNuevoItem");
    private readonly Button _btnGuardarItem = Ui.Boton("btnGuardarItem", true);
    private readonly Button _btnBajaItem = Ui.Boton("btnBajaItem");
    private ItemCatalogo _itemActual = new();
    private bool _sincronizando;

    /// <summary>
    /// Construye el formulario.
    /// </summary>
    public FrmCatalogo()
    {
        Name = "FrmCatalogo";
        Size = new Size(1150, 700);
        MinimumSize = new Size(950, 560);
        ConstruirInterfaz();
        ConectarEventos();
        ServiciosApp.CatalogoActualizado += AlActualizarCatalogo;
    }

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Cargar();
        Limpiar();
    }

    /// <inheritdoc />
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ServiciosApp.CatalogoActualizado -= AlActualizarCatalogo;
        base.OnFormClosed(e);
    }

    /// <summary>Atajos: Ctrl+N nuevo, Ctrl+S guardar, F5 recargar.</summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.N)
        {
            Limpiar();
            e.Handled = true;
        }
        else if (e.Control && e.KeyCode == Keys.S)
        {
            Guardar();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.F5)
        {
            Cargar();
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void AlTraducir()
    {
        Ui.LlenarOpciones(_cmbTipoItem, Ui.OpcionesEnum<TipoItem>("TipoItem"));
        ActualizarBotonBaja();
    }

    /// <summary>Construye la distribución de controles.</summary>
    private void ConstruirInterfaz()
    {
        var tlpBusqueda = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 4, Padding = new Padding(8) };
        tlpBusqueda.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpBusqueda.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tlpBusqueda.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpBusqueda.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpBusqueda.Controls.Add(Ui.Etiqueta("lblBuscarCatalogo"), 0, 0);
        tlpBusqueda.Controls.Add(_txtBuscar, 1, 0);
        tlpBusqueda.Controls.Add(_chkMostrarInactivos, 2, 0);
        tlpBusqueda.Controls.Add(_btnImportarCsv, 3, 0);

        Ui.Columna(_dgvCatalogo, "colCodigo", nameof(ItemCatalogo.Codigo), 60);
        Ui.Columna(_dgvCatalogo, "colDescripcion", nameof(ItemCatalogo.Descripcion), 170);
        Ui.Columna(_dgvCatalogo, "colTipoItem", nameof(ItemCatalogo.Tipo), 60);
        Ui.Columna(_dgvCatalogo, "colPrecio", nameof(ItemCatalogo.Precio), 60, "N2", true);
        Ui.Columna(_dgvCatalogo, "colExistencia", nameof(ItemCatalogo.Existencia), 50, alinearDerecha: true);
        Ui.ColumnaCasilla(_dgvCatalogo, "colActivo", nameof(ItemCatalogo.Activo), 35);
        _txtCodigo.CharacterCasing = CharacterCasing.Upper;

        var grpDatosItem = Ui.Grupo("grpDatosItem");
        grpDatosItem.Controls.Add(Ui.BarraBotones(_btnNuevoItem, _btnGuardarItem, _btnBajaItem));
        grpDatosItem.Controls.Add(Ui.RejillaCampos(
            (Ui.Etiqueta("lblCodigo"), _txtCodigo),
            (Ui.Etiqueta("lblDescripcion"), _txtDescripcion),
            (Ui.Etiqueta("lblTipoItem"), _cmbTipoItem),
            (Ui.Etiqueta("lblPrecio"), _nudPrecio),
            (Ui.Etiqueta("lblExistencia"), _nudExistencia)));
        Ui.NormalizarHijos(grpDatosItem);

        var spcCatalogo = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel2, SplitterWidth = 6 };
        spcCatalogo.Panel1.Padding = new Padding(8, 0, 0, 8);
        spcCatalogo.Panel1.Controls.Add(_dgvCatalogo);
        spcCatalogo.Panel2.Controls.Add(grpDatosItem);

        Controls.Add(spcCatalogo);
        Controls.Add(tlpBusqueda);
        Load += (_, _) => spcCatalogo.SplitterDistance = Math.Max(400, ClientSize.Width - 430);
    }

    /// <summary>Conecta eventos.</summary>
    private void ConectarEventos()
    {
        _txtBuscar.TextChanged += (_, _) => Cargar();
        _chkMostrarInactivos.CheckedChanged += (_, _) => Cargar();
        _btnImportarCsv.Click += (_, _) => new FrmImportarCsv().Show(Owner);
        _btnNuevoItem.Click += (_, _) => Limpiar();
        _btnGuardarItem.Click += (_, _) => Guardar();
        _btnBajaItem.Click += (_, _) => CambiarEstado();
        _dgvCatalogo.SelectionChanged += (_, _) =>
        {
            if (!_sincronizando)
            {
                DiferirSiHayHandle(MostrarSeleccionado);
            }
        };
        _dgvCatalogo.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || _dgvCatalogo.Rows[e.RowIndex].DataBoundItem is not ItemCatalogo item || e.CellStyle is null)
            {
                return;
            }

            if (_dgvCatalogo.Columns[e.ColumnIndex].Name == "colTipoItem")
            {
                e.Value = Localizador.T($"TipoItem.{item.Tipo}");
                e.FormattingApplied = true;
            }

            if (!item.Activo)
            {
                e.CellStyle.ForeColor = Color.Gray;
            }
            else if (item.Tipo == TipoItem.Refaccion && item.Existencia < ExistenciaMinima)
            {
                e.CellStyle.BackColor = Color.FromArgb(255, 224, 178); // existencia baja
            }
        };

        // El precio se selecciona completo al entrar para capturar rápido.
        _nudPrecio.Enter += (_, _) => _nudPrecio.Select(0, _nudPrecio.Text.Length);
    }

    /// <summary>Carga el catálogo según la búsqueda.</summary>
    private void Cargar()
    {
        try
        {
            var items = ServiciosApp.Catalogo.Buscar(_txtBuscar.Text, _chkMostrarInactivos.Checked);

            // Mientras se recarga se ignoran los eventos de selección automática de la tabla y
            // después se vuelve a marcar el elemento que se está editando.
            _sincronizando = true;
            try
            {
                _dgvCatalogo.DataSource = items;
                _dgvCatalogo.ClearSelection();
                var indice = _itemActual.EsNueva ? -1 : items.FindIndex(i => i.Id == _itemActual.Id);
                if (indice >= 0)
                {
                    _dgvCatalogo.CurrentCell = _dgvCatalogo.Rows[indice].Cells[0];
                    _dgvCatalogo.Rows[indice].Selected = true;
                }
            }
            finally
            {
                _sincronizando = false;
            }
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Muestra el elemento seleccionado.</summary>
    private void MostrarSeleccionado()
    {
        if (_dgvCatalogo.CurrentRow?.DataBoundItem is not ItemCatalogo item || !_dgvCatalogo.CurrentRow.Selected)
        {
            return;
        }

        _itemActual = item;
        _txtCodigo.Text = item.Codigo;
        _txtDescripcion.Text = item.Descripcion;
        Ui.SeleccionarOpcion(_cmbTipoItem, item.Tipo);
        _nudPrecio.Value = Math.Min(item.Precio, _nudPrecio.Maximum);
        _nudExistencia.Value = Math.Min(item.Existencia, (int)_nudExistencia.Maximum);
        ActualizarBotonBaja();
    }

    /// <summary>Limpia el formulario para un elemento nuevo.</summary>
    private void Limpiar()
    {
        _itemActual = new ItemCatalogo();
        _txtCodigo.Clear();
        _txtDescripcion.Clear();
        _nudPrecio.Value = 0;
        _nudExistencia.Value = 0;
        _dgvCatalogo.ClearSelection();
        ActualizarBotonBaja();
        _txtCodigo.Focus();
    }

    /// <summary>Ajusta el texto y estado del botón de baja/reactivar.</summary>
    private void ActualizarBotonBaja()
    {
        _btnBajaItem.Enabled = !_itemActual.EsNueva;
        _btnBajaItem.Text = Localizador.T(_itemActual.Activo || _itemActual.EsNueva ? "btnBajaItem" : "btnReactivarItem");
    }

    /// <summary>Guarda el elemento.</summary>
    private void Guardar()
    {
        var item = new ItemCatalogo
        {
            Id = _itemActual.Id,
            Codigo = _txtCodigo.Text,
            Descripcion = _txtDescripcion.Text.Trim(),
            Tipo = Ui.ValorSeleccionado<TipoItem>(_cmbTipoItem),
            Precio = _nudPrecio.Value,
            Existencia = (int)_nudExistencia.Value,
            Activo = _itemActual.Activo
        };

        try
        {
            ServiciosApp.Catalogo.Guardar(item);
            _itemActual = item;
            ServiciosApp.NotificarCatalogoActualizado(this);
            Mensajes.Info(this, "Mensaje.ItemGuardado", item.Codigo);
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Baja lógica o reactivación.</summary>
    private void CambiarEstado()
    {
        if (_itemActual.EsNueva)
        {
            return;
        }

        if (_itemActual.Activo && !Mensajes.Confirmar(this, "Mensaje.ConfirmarBajaItem", _itemActual.Codigo))
        {
            return;
        }

        try
        {
            ServiciosApp.Catalogo.CambiarEstado(_itemActual.Id, !_itemActual.Activo);
            _itemActual.Activo = !_itemActual.Activo;
            ServiciosApp.NotificarCatalogoActualizado(this);
            ActualizarBotonBaja();
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Evento propio: el catálogo cambió (por ejemplo tras importar un CSV).</summary>
    /// <param name="sender">Origen.</param>
    /// <param name="e">Argumentos.</param>
    private void AlActualizarCatalogo(object? sender, EventArgs e) => Cargar();
}
