using TallerMecanico.Servicios.Localizacion;

namespace TallerMecanico.UI.Comun;

/// <summary>
/// Opción de un ComboBox cuyo texto se traduce según el idioma activo.
/// </summary>
/// <typeparam name="T">Tipo del valor.</typeparam>
/// <param name="Valor">Valor de la opción.</param>
/// <param name="Clave">Clave de traducción del texto.</param>
public sealed record OpcionCombo<T>(T Valor, string Clave)
{
    /// <summary>Texto traducido que muestra el ComboBox.</summary>
    /// <returns>Texto.</returns>
    public override string ToString() => Localizador.T(Clave);
}

/// <summary>
/// Fábrica de controles con estilo uniforme. Los textos NO se asignan aquí: los pone
/// <see cref="FormularioBase"/> a partir del nombre del control (clave de traducción).
/// </summary>
public static class Ui
{
    /// <summary>Crea una etiqueta.</summary>
    /// <param name="nombre">Nombre (prefijo lbl).</param>
    /// <returns>Etiqueta.</returns>
    public static Label Etiqueta(string nombre) => new()
    {
        Name = nombre,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 8, 3, 3)
    };

    /// <summary>Crea una etiqueta que muestra un valor (no se traduce).</summary>
    /// <param name="nombre">Nombre (prefijo lbl).</param>
    /// <param name="negrita">Si se muestra en negrita.</param>
    /// <returns>Etiqueta.</returns>
    public static Label Valor(string nombre, bool negrita = false) => new()
    {
        Name = nombre,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 8, 3, 3),
        Font = negrita ? new Font(Tema.FuenteBase, FontStyle.Bold) : Tema.FuenteBase
    };

    /// <summary>Crea una caja de texto.</summary>
    /// <param name="nombre">Nombre (prefijo txt).</param>
    /// <param name="longitudMaxima">Longitud máxima.</param>
    /// <returns>Caja de texto.</returns>
    public static TextBox Texto(string nombre, int longitudMaxima = 100) => new()
    {
        Name = nombre,
        MaxLength = longitudMaxima,
        Dock = DockStyle.Fill,
        Margin = new Padding(3, 4, 3, 4)
    };

    /// <summary>Crea un botón.</summary>
    /// <param name="nombre">Nombre (prefijo btn).</param>
    /// <param name="primario">Si es la acción principal (color de énfasis).</param>
    /// <returns>Botón.</returns>
    public static Button Boton(string nombre, bool primario = false)
    {
        var boton = new Button
        {
            Name = nombre,
            AutoSize = true,
            MinimumSize = new Size(110, 34),
            Padding = new Padding(8, 2, 8, 2),
            Margin = new Padding(4),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            BackColor = primario ? Tema.Primario : Color.White,
            ForeColor = primario ? Color.White : Tema.Primario,
            UseVisualStyleBackColor = false
        };
        boton.FlatAppearance.BorderColor = Tema.Primario;
        boton.EnabledChanged += (_, _) =>
        {
            // Un botón deshabilitado se muestra en gris para que el usuario lo distinga.
            boton.BackColor = !boton.Enabled ? Color.Gainsboro : primario ? Tema.Primario : Color.White;
            boton.FlatAppearance.BorderColor = boton.Enabled ? Tema.Primario : Color.Silver;
        };
        return boton;
    }

    /// <summary>Crea una lista desplegable de solo selección.</summary>
    /// <param name="nombre">Nombre (prefijo cmb).</param>
    /// <returns>ComboBox.</returns>
    public static ComboBox Combo(string nombre) => new()
    {
        Name = nombre,
        DropDownStyle = ComboBoxStyle.DropDownList,
        Dock = DockStyle.Fill,
        Margin = new Padding(3, 4, 3, 4)
    };

    /// <summary>Crea una casilla.</summary>
    /// <param name="nombre">Nombre (prefijo chk).</param>
    /// <returns>CheckBox.</returns>
    public static CheckBox Casilla(string nombre) => new()
    {
        Name = nombre,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, 6, 3, 3)
    };

    /// <summary>Crea un control numérico.</summary>
    /// <param name="nombre">Nombre (prefijo nud).</param>
    /// <param name="minimo">Valor mínimo.</param>
    /// <param name="maximo">Valor máximo.</param>
    /// <param name="decimales">Decimales.</param>
    /// <returns>NumericUpDown.</returns>
    public static NumericUpDown Numero(string nombre, decimal minimo, decimal maximo, int decimales = 0) => new()
    {
        Name = nombre,
        Minimum = minimo,
        Maximum = maximo,
        DecimalPlaces = decimales,
        ThousandsSeparator = true,
        Dock = DockStyle.Fill,
        Margin = new Padding(3, 4, 3, 4),
        TextAlign = HorizontalAlignment.Right
    };

    /// <summary>Crea un selector de fecha u hora.</summary>
    /// <param name="nombre">Nombre (prefijo dtp).</param>
    /// <param name="soloHora">Si solo muestra la hora (HH:mm).</param>
    /// <returns>DateTimePicker.</returns>
    public static DateTimePicker Fecha(string nombre, bool soloHora = false)
    {
        var selector = new DateTimePicker
        {
            Name = nombre,
            Dock = DockStyle.Fill,
            Margin = new Padding(3, 4, 3, 4),
            Format = soloHora ? DateTimePickerFormat.Custom : DateTimePickerFormat.Short
        };
        if (soloHora)
        {
            selector.CustomFormat = "HH:mm";
            selector.ShowUpDown = true;
        }

        return selector;
    }

    /// <summary>
    /// Crea una tabla de solo lectura con estilo uniforme (selección por fila completa).
    /// </summary>
    /// <param name="nombre">Nombre (prefijo dgv).</param>
    /// <returns>DataGridView.</returns>
    public static DataGridView Tabla(string nombre)
    {
        var tabla = new DataGridView
        {
            Name = nombre,
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 34,
            RowTemplate = { Height = 28 },
            StandardTab = true
        };
        tabla.ColumnHeadersDefaultCellStyle.BackColor = Tema.Primario;
        tabla.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        tabla.ColumnHeadersDefaultCellStyle.Font = new Font(Tema.FuenteBase, FontStyle.Bold);
        tabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tema.Primario;
        tabla.DefaultCellStyle.SelectionBackColor = Tema.PrimarioClaro;
        tabla.DefaultCellStyle.SelectionForeColor = Color.White;
        tabla.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 249, 251);
        return tabla;
    }

    /// <summary>Agrega una columna de texto enlazada a una propiedad.</summary>
    /// <param name="tabla">Tabla destino.</param>
    /// <param name="nombre">Nombre de la columna (prefijo col; clave de traducción).</param>
    /// <param name="propiedad">Propiedad enlazada.</param>
    /// <param name="peso">Peso relativo del ancho.</param>
    /// <param name="formato">Formato opcional (ej. N2).</param>
    /// <param name="alinearDerecha">Alinear a la derecha (números).</param>
    /// <returns>La columna creada.</returns>
    public static DataGridViewTextBoxColumn Columna(DataGridView tabla, string nombre, string propiedad, float peso = 100,
        string? formato = null, bool alinearDerecha = false)
    {
        var columna = new DataGridViewTextBoxColumn
        {
            Name = nombre,
            DataPropertyName = propiedad,
            FillWeight = peso,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        if (formato is not null)
        {
            columna.DefaultCellStyle.Format = formato;
        }

        if (alinearDerecha)
        {
            columna.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }

        tabla.Columns.Add(columna);
        return columna;
    }

    /// <summary>Agrega una columna de casilla enlazada a una propiedad booleana.</summary>
    /// <param name="tabla">Tabla destino.</param>
    /// <param name="nombre">Nombre de la columna.</param>
    /// <param name="propiedad">Propiedad enlazada.</param>
    /// <param name="peso">Peso relativo.</param>
    public static void ColumnaCasilla(DataGridView tabla, string nombre, string propiedad, float peso = 50) =>
        tabla.Columns.Add(new DataGridViewCheckBoxColumn
        {
            Name = nombre,
            DataPropertyName = propiedad,
            FillWeight = peso,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });

    /// <summary>
    /// Crea una rejilla de dos columnas (etiqueta | control) para formularios de captura.
    /// </summary>
    /// <param name="filas">Pares etiqueta/control. Si la etiqueta es null el control ocupa ambas columnas.</param>
    /// <returns>TableLayoutPanel.</returns>
    public static TableLayoutPanel RejillaCampos(params (Control? Etiqueta, Control Control)[] filas)
    {
        var rejilla = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Padding = new Padding(4)
        };
        rejilla.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        rejilla.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        foreach (var (etiqueta, control) in filas)
        {
            var fila = rejilla.RowCount++;
            rejilla.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            if (etiqueta is null)
            {
                rejilla.Controls.Add(control, 0, fila);
                rejilla.SetColumnSpan(control, 2);
            }
            else
            {
                rejilla.Controls.Add(etiqueta, 0, fila);
                rejilla.Controls.Add(control, 1, fila);
            }
        }

        return rejilla;
    }

    /// <summary>Crea un panel de botones alineado a la derecha.</summary>
    /// <param name="botones">Botones a agregar en orden.</param>
    /// <returns>FlowLayoutPanel.</returns>
    public static FlowLayoutPanel BarraBotones(params Control[] botones)
    {
        var barra = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(2)
        };
        barra.Controls.AddRange(botones);
        return barra;
    }

    /// <summary>Crea un GroupBox que contiene un control.</summary>
    /// <param name="nombre">Nombre (prefijo grp).</param>
    /// <param name="dock">Acoplamiento.</param>
    /// <returns>GroupBox.</returns>
    public static GroupBox Grupo(string nombre, DockStyle dock = DockStyle.Fill) => new()
    {
        Name = nombre,
        Dock = dock,
        Padding = new Padding(8),
        Margin = new Padding(6),
        Font = Tema.FuenteSubtitulo,
        ForeColor = Tema.Primario
    };

    /// <summary>
    /// Restablece la fuente y el color normales en los hijos de un GroupBox (los GroupBox usan
    /// fuente de subtítulo y sus hijos la heredarían).
    /// </summary>
    /// <param name="grupo">Grupo.</param>
    public static void NormalizarHijos(Control grupo)
    {
        foreach (Control hijo in grupo.Controls)
        {
            hijo.Font = Tema.FuenteBase;
            hijo.ForeColor = SystemColors.ControlText;
        }
    }

    /// <summary>
    /// Llena un ComboBox con opciones traducibles conservando la selección actual.
    /// </summary>
    /// <typeparam name="T">Tipo del valor.</typeparam>
    /// <param name="combo">ComboBox.</param>
    /// <param name="opciones">Opciones.</param>
    public static void LlenarOpciones<T>(ComboBox combo, IEnumerable<OpcionCombo<T>> opciones)
    {
        var haySeleccion = combo.SelectedItem is OpcionCombo<T>;
        var seleccion = haySeleccion ? ((OpcionCombo<T>)combo.SelectedItem!).Valor : default;
        var lista = opciones.ToList();
        combo.BeginUpdate();
        combo.Items.Clear();
        foreach (var opcion in lista)
        {
            combo.Items.Add(opcion);
        }

        var indice = haySeleccion ? lista.FindIndex(o => Equals(o.Valor, seleccion)) : -1;
        combo.SelectedIndex = indice >= 0 ? indice : (lista.Count > 0 ? 0 : -1);
        combo.EndUpdate();
    }

    /// <summary>Opciones de un enum con claves "Prefijo.Valor".</summary>
    /// <typeparam name="T">Enum.</typeparam>
    /// <param name="prefijo">Prefijo de la clave (ej. "Estatus").</param>
    /// <returns>Opciones.</returns>
    public static IEnumerable<OpcionCombo<T>> OpcionesEnum<T>(string prefijo) where T : struct, Enum =>
        Enum.GetValues<T>().Select(v => new OpcionCombo<T>(v, $"{prefijo}.{v}"));

    /// <summary>Selecciona en un ComboBox la opción con el valor indicado.</summary>
    /// <typeparam name="T">Tipo del valor.</typeparam>
    /// <param name="combo">ComboBox.</param>
    /// <param name="valor">Valor a seleccionar.</param>
    public static void SeleccionarOpcion<T>(ComboBox combo, T valor)
    {
        for (var i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is OpcionCombo<T> opcion && Equals(opcion.Valor, valor))
            {
                combo.SelectedIndex = i;
                return;
            }
        }
    }

    /// <summary>Selecciona en un ComboBox de entidades la que tiene el Id indicado.</summary>
    /// <param name="combo">ComboBox cuyos elementos son entidades.</param>
    /// <param name="id">Id buscado.</param>
    public static void SeleccionarPorId(ComboBox combo, int id)
    {
        for (var i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is Dominio.Entidades.EntidadBase entidad && entidad.Id == id)
            {
                combo.SelectedIndex = i;
                return;
            }
        }
    }

    /// <summary>Valor seleccionado de un ComboBox de opciones.</summary>
    /// <typeparam name="T">Tipo del valor.</typeparam>
    /// <param name="combo">ComboBox.</param>
    /// <returns>Valor seleccionado o default.</returns>
    public static T? ValorSeleccionado<T>(ComboBox combo) => combo.SelectedItem is OpcionCombo<T> opcion ? opcion.Valor : default;
}
