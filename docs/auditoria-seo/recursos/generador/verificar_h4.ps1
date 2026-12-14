$ErrorActionPreference = 'Stop'
$ruta = 'D:\proyecto-Web1\worktrees\proyecto-en-desarrollo\docs\auditoria-seo\recursos\simulador-coeficientes-de-reparto.xlsx'
$xl = New-Object -ComObject Excel.Application
$xl.Visible = $false
$xl.DisplayAlerts = $false
try {
    $wb = $xl.Workbooks.Open($ruta)
    $ws = $wb.Worksheets.Item('Simulador')
    function Leer($t) {
        $xl.CalculateFull()
        $f = @(); foreach ($r in 20, 21, 31, 32) { $f += [string]$ws.Range("F$r").Value2 }
        "{0} | F20={1} F21={2} F31={3} F32={4} | sumaF={5} G20={6} H20={7} totalG={8} totalH={9} | {10}" -f $t,
            $f[0], $f[1], $f[2], $f[3], $ws.Range('F60').Value2, $ws.Range('G20').Value2, $ws.Range('H20').Value2,
            $ws.Range('G60').Value2, $ws.Range('H60').Value2, $ws.Range('B61').Value2
    }
    # Errores en cualquier celda con fórmula
    function Errores {
        $n = 0
        foreach ($h in $wb.Worksheets) {
            $u = $h.UsedRange
            foreach ($c in $u.Cells) { if ($c.HasFormula -and ($c.Value2 -is [int])) { if ($c.Text -like '#*') { $n++; "ERROR " + $h.Name + '!' + $c.Address() } } }
        }
        "errores: $n"
    }
    Leer 'cuota (ejemplo)'
    Errores
    $ws.Range('D10').Value2 = 'Partes iguales'; Leer 'partes iguales'
    $ws.Range('D10').Value2 = 'Superficie'; Leer 'superficie sin datos'
    $ws.Range('D10').Value2 = 'Mixto'; $ws.Range('D12').Value2 = 'Consumo anual'; Leer 'mixto+consumo sin datos'
    $i = 0; foreach ($v in 2400, 3600, 1200, 4800, 2400, 2400, 3600, 1200, 2400, 2400, 3600, 1200) { $ws.Range("E$(20 + $i)").Value2 = $v; $i++ }
    Leer 'mixto 50% + consumo'
    $ws.Range('D10').Value2 = 'Consumo anual'; Leer 'consumo'
    $ws.Range('D10').Value2 = 'Cuota de participación'; Leer 'cuota (criterio escrito desde el script)'
    $ws.Range('A32').Value2 = 'Vivienda 13'; Leer 'cuota con fila 13 sin cuota'
    $ws.Range('B32').Value2 = 8.33; Leer 'cuota con 13 viviendas'
    $wb.Close($false)
    # Abrir otra vez, recalcular el ejemplo original y guardar con los valores calculados
    $wb = $xl.Workbooks.Open($ruta)
    $xl.CalculateFull()
    $wb.Worksheets.Item('Simulador').Activate()
    $wb.Save()
    $wb.Close($false)
    'guardado con valores calculados'
} finally {
    $xl.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($xl) | Out-Null
}
