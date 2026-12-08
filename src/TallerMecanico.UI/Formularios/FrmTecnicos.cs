using System.ComponentModel;
using TallerMecanico.Dominio.Entidades;
using TallerMecanico.Servicios.Localizacion;
using TallerMecanico.UI.Comun;

namespace TallerMecanico.UI.Formularios;

/// <summary>
/// Administración de técnicos / especialistas.
/// </summary>
[DesignerCategory("Code")]
public class FrmTecnicos : FormularioBase
{
    private readonly CheckBox _chkMostrarInactivos = Ui.Casilla("chkMostrarInactivos");
    private readonly DataGridView _dgvTecnicos = Ui.Tabla("dgvTecnicos");
    private readonly TextBox _txtNombre = Ui.Texto("txtNombreTecnico");
    private readonly TextBox _txtEspecialidad = Ui.Texto("txtEspecialidad", 80);
    private readonly Button _btnNuevo = Ui.Boton("btnNuevoTecnico");
    private readonly Button _btnGuardar = Ui.Boton("btnGuardarTecnico", true);
    private readonly Button _btnBaja = Ui.Boton("btnBajaTecnico");
    private Tecnico _tecnicoActual = new();
    private bool _sincronizando;

    /// <summary>
    /// Construye el formulario.
    /// </summary>
    public FrmTecnicos()
    {
        Name = "FrmTecnicos";
        Size = new Size(900, 560);
        MinimumSize = new Size(760, 460);

        Ui.Columna(_dgvTecnicos, "colId", nameof(Tecnico.Id), 25);
        Ui.Columna(_dgvTecnicos, "colNombre", nameof(Tecnico.Nombre), 120);
        Ui.Columna(_dgvTecnicos, "colEspecialidad", nameof(Tecnico.Especialidad), 120);
        Ui.ColumnaCasilla(_dgvTecnicos, "colActivo", nameof(Tecnico.Activo), 40);

        var grpDatosTecnico = Ui.Grupo("grpDatosTecnico", DockStyle.Right);
        grpDatosTecnico.Width = 380;
        grpDatosTecnico.Controls.Add(Ui.BarraBotones(_btnNuevo, _btnGuardar, _btnBaja));
        grpDatosTecnico.Controls.Add(Ui.RejillaCampos(
            (Ui.Etiqueta("lblNombreTecnico"), _txtNombre),
            (Ui.Etiqueta("lblEspecialidad"), _txtEspecialidad)));
        Ui.NormalizarHijos(grpDatosTecnico);

        var pnlTabla = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
        pnlTabla.Controls.Add(_dgvTecnicos);
        var pnlFiltro = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 8, 8, 0) };
        pnlFiltro.Controls.Add(_chkMostrarInactivos);

        Controls.Add(pnlTabla);
        Controls.Add(grpDatosTecnico);
        Controls.Add(pnlFiltro);

        _chkMostrarInactivos.CheckedChanged += (_, _) => Cargar();
        _dgvTecnicos.SelectionChanged += (_, _) =>
        {
            if (!_sincronizando)
            {
                DiferirSiHayHandle(MostrarSeleccionado);
            }
        };
        _btnNuevo.Click += (_, _) => Limpiar();
        _btnGuardar.Click += (_, _) => Guardar();
        _btnBaja.Click += (_, _) => CambiarEstado();
    }

    /// <inheritdoc />
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Cargar();
        Limpiar();
    }

    /// <inheritdoc />
    protected override void AlTraducir() => ActualizarBotonBaja();

    /// <summary>Carga los técnicos.</summary>
    private void Cargar()
    {
        try
        {
            var tecnicos = ServiciosApp.Catalogo.ObtenerTecnicos(_chkMostrarInactivos.Checked);

            // Se ignoran los eventos de selección automática mientras se recarga la tabla y
            // después se vuelve a marcar el técnico que se está editando.
            _sincronizando = true;
            try
            {
                _dgvTecnicos.DataSource = tecnicos;
                _dgvTecnicos.ClearSelection();
                var indice = _tecnicoActual.EsNueva ? -1 : tecnicos.FindIndex(t => t.Id == _tecnicoActual.Id);
                if (indice >= 0)
                {
                    _dgvTecnicos.CurrentCell = _dgvTecnicos.Rows[indice].Cells[0];
                    _dgvTecnicos.Rows[indice].Selected = true;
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

    /// <summary>Muestra el técnico seleccionado.</summary>
    private void MostrarSeleccionado()
    {
        if (_dgvTecnicos.CurrentRow?.DataBoundItem is not Tecnico tecnico || !_dgvTecnicos.CurrentRow.Selected)
        {
            return;
        }

        _tecnicoActual = tecnico;
        _txtNombre.Text = tecnico.Nombre;
        _txtEspecialidad.Text = tecnico.Especialidad;
        ActualizarBotonBaja();
    }

    /// <summary>Limpia para capturar un técnico nuevo.</summary>
    private void Limpiar()
    {
        _tecnicoActual = new Tecnico();
        _txtNombre.Clear();
        _txtEspecialidad.Clear();
        _dgvTecnicos.ClearSelection();
        ActualizarBotonBaja();
        _txtNombre.Focus();
    }

    /// <summary>Ajusta el botón de baja/reactivar.</summary>
    private void ActualizarBotonBaja()
    {
        _btnBaja.Enabled = !_tecnicoActual.EsNueva;
        _btnBaja.Text = Localizador.T(_tecnicoActual.Activo || _tecnicoActual.EsNueva ? "btnBajaTecnico" : "btnReactivarTecnico");
    }

    /// <summary>Guarda el técnico.</summary>
    private void Guardar()
    {
        var tecnico = new Tecnico
        {
            Id = _tecnicoActual.Id,
            Nombre = _txtNombre.Text.Trim(),
            Especialidad = _txtEspecialidad.Text.Trim(),
            Activo = _tecnicoActual.Activo
        };

        try
        {
            ServiciosApp.Catalogo.GuardarTecnico(tecnico);
            _tecnicoActual = tecnico;
            Cargar();
            Mensajes.Info(this, "Mensaje.TecnicoGuardado", tecnico.Nombre);
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }

    /// <summary>Baja lógica o reactivación.</summary>
    private void CambiarEstado()
    {
        if (_tecnicoActual.EsNueva)
        {
            return;
        }

        try
        {
            ServiciosApp.Catalogo.CambiarEstadoTecnico(_tecnicoActual.Id, !_tecnicoActual.Activo);
            _tecnicoActual.Activo = !_tecnicoActual.Activo;
            Cargar();
            ActualizarBotonBaja();
        }
        catch (Exception ex)
        {
            Mensajes.MostrarExcepcion(this, ex);
        }
    }
}
