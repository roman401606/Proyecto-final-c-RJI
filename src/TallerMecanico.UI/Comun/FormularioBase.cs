using System.ComponentModel;
using TallerMecanico.Servicios.Localizacion;

namespace TallerMecanico.UI.Comun;

/// <summary>
/// Formulario base de la aplicación. Se encarga de:
/// <list type="bullet">
/// <item>Aplicar el estilo común (fuente, colores, posición).</item>
/// <item>Suscribirse al evento <see cref="Localizador.IdiomaCambiado"/> y traducir todos los
/// controles, menús, columnas, marcas de agua y ayudas en tiempo real.</item>
/// <item>Atajos de teclado comunes (Esc cierra la ventana).</item>
/// </list>
/// La traducción se basa en el <see cref="Control.Name"/> de cada control: si existe una clave
/// con ese nombre se usa como texto. Así los formularios no contienen textos fijos.
/// </summary>
[DesignerCategory("Code")]
public class FormularioBase : Form
{
    /// <summary>
    /// Crea el formulario con el estilo común.
    /// </summary>
    public FormularioBase()
    {
        Font = Tema.FuenteBase;
        BackColor = Tema.Fondo;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        TtpAyuda = new ToolTip { AutoPopDelay = 8000, InitialDelay = 400 };
    }

    /// <summary>Componente de ayudas emergentes (tooltips) traducidas.</summary>
    protected ToolTip TtpAyuda { get; }

    /// <summary>Si es <c>true</c>, la tecla Esc cierra el formulario.</summary>
    protected bool CerrarConEscape { get; set; } = true;

    /// <summary>
    /// Evento de ciclo de vida: al cargar se suscribe al cambio de idioma y traduce.
    /// </summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnLoad(EventArgs e)
    {
        Localizador.IdiomaCambiado += AlCambiarIdioma;
        AplicarIdioma();
        base.OnLoad(e);
    }

    /// <summary>
    /// Evento de ciclo de vida: al cerrar se cancela la suscripción (evita fugas de memoria).
    /// </summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Localizador.IdiomaCambiado -= AlCambiarIdioma;
        TtpAyuda.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>
    /// Evento de teclado: Esc cierra el formulario.
    /// </summary>
    /// <param name="e">Argumentos.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (CerrarConEscape && e.KeyCode == Keys.Escape)
        {
            e.Handled = true;
            Close();
            return;
        }

        base.OnKeyDown(e);
    }

    /// <summary>
    /// Traduce el formulario completo. Las subclases pueden sobrescribir <see cref="AlTraducir"/>
    /// para actualizar contenido dinámico (combos, totales, etc.).
    /// </summary>
    protected void AplicarIdioma()
    {
        SuspendLayout();
        if (Localizador.Existe(Name))
        {
            Text = Localizador.T(Name);
        }

        TraducirControles(Controls);
        AlTraducir();
        ResumeLayout(true);
    }

    /// <summary>
    /// Ejecuta una acción después de que termine el evento actual (BeginInvoke). Se usa en los
    /// eventos de selección de las tablas: actualizar el panel de detalle dentro del evento puede
    /// deshabilitar el botón que tiene el foco; el foco pasa entonces a la tabla mientras ésta
    /// todavía cambia su celda actual y .NET lanza "llamada reentrante a SetCurrentCellAddressCore".
    /// </summary>
    /// <param name="accion">Acción a ejecutar.</param>
    protected void DiferirSiHayHandle(Action accion)
    {
        if (IsHandleCreated && !IsDisposed)
        {
            BeginInvoke(accion);
        }
    }

    /// <summary>
    /// Punto de extensión para traducir contenido que no depende del nombre del control.
    /// </summary>
    protected virtual void AlTraducir()
    {
    }

    /// <summary>Manejador del evento de cambio de idioma.</summary>
    /// <param name="sender">Origen.</param>
    /// <param name="e">Argumentos.</param>
    private void AlCambiarIdioma(object? sender, IdiomaCambiadoEventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(AplicarIdioma);
        }
        else
        {
            AplicarIdioma();
        }
    }

    /// <summary>Recorre recursivamente los controles y los traduce.</summary>
    /// <param name="controles">Colección de controles.</param>
    private void TraducirControles(Control.ControlCollection controles)
    {
        foreach (Control control in controles)
        {
            var nombre = control.Name;
            if (!string.IsNullOrEmpty(nombre))
            {
                if (Localizador.Existe(nombre) && control is not TextBoxBase and not ComboBox and not NumericUpDown and not DateTimePicker)
                {
                    control.Text = Localizador.T(nombre);
                }

                if (control is TextBox caja && Localizador.Existe($"{nombre}.Marca"))
                {
                    caja.PlaceholderText = Localizador.T($"{nombre}.Marca");
                }

                if (Localizador.Existe($"{nombre}.Ayuda"))
                {
                    TtpAyuda.SetToolTip(control, Localizador.T($"{nombre}.Ayuda"));
                }
            }

            switch (control)
            {
                case ToolStrip barra:
                    TraducirElementos(barra.Items);
                    break;
                case DataGridView tabla:
                    foreach (DataGridViewColumn columna in tabla.Columns)
                    {
                        if (Localizador.Existe(columna.Name))
                        {
                            columna.HeaderText = Localizador.T(columna.Name);
                        }
                    }

                    tabla.Invalidate(); // vuelve a formatear celdas con textos traducidos
                    break;
            }

            if (control.HasChildren)
            {
                TraducirControles(control.Controls);
            }
        }
    }

    /// <summary>Traduce elementos de menús, barras de herramientas y barras de estado.</summary>
    /// <param name="elementos">Elementos.</param>
    private static void TraducirElementos(ToolStripItemCollection elementos)
    {
        foreach (ToolStripItem elemento in elementos)
        {
            if (!string.IsNullOrEmpty(elemento.Name) && Localizador.Existe(elemento.Name) && elemento is not ToolStripComboBox)
            {
                elemento.Text = Localizador.T(elemento.Name);
            }

            if (elemento is ToolStripDropDownItem desplegable)
            {
                TraducirElementos(desplegable.DropDownItems);
            }
        }
    }
}
