# Tổng hợp lớp tiếng trầm ("thịch") cho đòn đánh: sóng sin quét xuống + tiếng tách ngắn đầu đòn, ghi WAV 16-bit mono 44.1 kHz.
# Chạy: powershell -File FMODProject/Tools/make_sub.ps1   (ghi vào FMODProject/Assets/Synth)
$out = Join-Path $PSScriptRoot "..\Assets\Synth"
New-Item -ItemType Directory -Force $out | Out-Null

function Write-Wav([string]$path, [double[]]$s) {
    $sr = 44100; $n = $s.Length
    $peak = 0.0; foreach ($v in $s) { $a = [math]::Abs($v); if ($a -gt $peak) { $peak = $a } }
    $g = if ($peak -gt 0) { 0.89 / $peak } else { 1 }      # đỉnh -1 dBFS
    $ms = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $ms
    $w.Write([Text.Encoding]::ASCII.GetBytes("RIFF")); $w.Write([int](36 + $n * 2)); $w.Write([Text.Encoding]::ASCII.GetBytes("WAVEfmt "))
    $w.Write([int]16); $w.Write([int16]1); $w.Write([int16]1); $w.Write([int]$sr); $w.Write([int]($sr * 2)); $w.Write([int16]2); $w.Write([int16]16)
    $w.Write([Text.Encoding]::ASCII.GetBytes("data")); $w.Write([int]($n * 2))
    foreach ($v in $s) { $w.Write([int16][math]::Round([math]::Max(-1, [math]::Min(1, $v * $g)) * 32767)) }
    $w.Flush(); [IO.File]::WriteAllBytes($path, $ms.ToArray()); $w.Close()
}

# dur: giây, f0 -> f1: tần số đầu / cuối (Hz), tau: thời gian tắt dần, drive: độ "bão hoà" (dày tiếng), click: âm lượng tiếng tách, seed: biến thể
function New-Sub([double]$dur, [double]$f0, [double]$f1, [double]$tau, [double]$drive, [double]$click, [int]$seed) {
    $sr = 44100; $n = [int]($dur * $sr); $s = New-Object double[] $n
    $rnd = New-Object Random $seed; $ph = 0.0; $lp = 0.0
    for ($i = 0; $i -lt $n; $i++) {
        $t = $i / $sr
        $f = $f1 + ($f0 - $f1) * [math]::Exp(-$t / ($tau * 0.6))
        $ph += 2 * [math]::PI * $f / $sr
        $env = [math]::Min(1, $t / 0.003) * [math]::Exp(-$t / $tau)
        $v = [math]::Tanh([math]::Sin($ph) * $drive) / [math]::Tanh($drive) * $env
        if ($t -lt 0.012) {      # tiếng tách: nhiễu qua lọc thấp, tắt rất nhanh
            $lp += 0.35 * (($rnd.NextDouble() * 2 - 1) - $lp)
            $v += $lp * $click * [math]::Exp(-$t / 0.003)
        }
        $s[$i] = $v
    }
    # tắt mượt 8 ms cuối để không bụp
    $fade = [int](0.008 * $sr); for ($i = 0; $i -lt $fade; $i++) { $s[$n - 1 - $i] *= $i / $fade }
    return ,$s
}

Write-Wav (Join-Path $out "sub_light_000.wav") (New-Sub 0.22 105 50 0.065 1.6 0.6 1)
Write-Wav (Join-Path $out "sub_light_001.wav") (New-Sub 0.22 95 46 0.07 1.6 0.5 2)
Write-Wav (Join-Path $out "sub_light_002.wav") (New-Sub 0.2 115 54 0.06 1.5 0.7 3)
Write-Wav (Join-Path $out "sub_heavy_000.wav") (New-Sub 0.5 82 34 0.15 2.2 0.9 4)
Write-Wav (Join-Path $out "sub_heavy_001.wav") (New-Sub 0.5 74 31 0.17 2.4 0.8 5)
Write-Wav (Join-Path $out "sub_heavy_002.wav") (New-Sub 0.45 90 38 0.14 2.0 1.0 6)
Get-ChildItem $out | Select Name, Length
