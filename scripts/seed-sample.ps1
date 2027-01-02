# Seeds a sample Push/Pull/Legs regimen via the local MinMax API.
# Usage:
#   .\scripts\seed-sample.ps1
#   .\scripts\seed-sample.ps1 -BaseUrl http://localhost:5080 -ApiKey minmax-dev-key-change-me

param(
    [string]$BaseUrl = "http://localhost:5080",
    [string]$ApiKey = "minmax-dev-key-change-me"
)

$ErrorActionPreference = "Stop"
$headers = @{
    Authorization = "Bearer $ApiKey"
    "Content-Type" = "application/json"
}

function Invoke-Api($Method, $Path, $Body = $null) {
    $uri = "$BaseUrl$Path"
    if ($Body -ne $null) {
        return Invoke-RestMethod -Uri $uri -Method $Method -Headers $headers -Body ($Body | ConvertTo-Json -Depth 6)
    }
    return Invoke-RestMethod -Uri $uri -Method $Method -Headers $headers
}

Write-Host "Health..."
Invoke-Api Get "/health" | Out-Null

$muscleGroups = @(Invoke-Api Get "/muscle-groups")
$muscleBySlug = @{}
foreach ($mg in $muscleGroups) { $muscleBySlug[$mg.slug] = $mg }

function New-Muscle($Slug, $Role, $Activation = $null) {
    $mg = $muscleBySlug[$Slug]
    if (-not $mg) { throw "Unknown muscle slug: $Slug" }
    $item = @{
        muscleGroupId = $mg.id
        role = $Role
    }
    if ($null -ne $Activation) {
        $item.activation = $Activation
    }
    return $item
}

$exerciseNames = @(
    @{
        name = "Bench Press"; rest = 120; muscle = "Chest"
        muscles = @(
            (New-Muscle "chest" "primary" 1.0),
            (New-Muscle "front-delts" "secondary" 0.35),
            (New-Muscle "triceps" "secondary" 0.35)
        )
    },
    @{
        name = "Overhead Press"; rest = 90; muscle = "Shoulders"
        muscles = @(
            (New-Muscle "front-delts" "primary" 1.0),
            (New-Muscle "side-delts" "secondary" 0.35),
            (New-Muscle "triceps" "secondary" 0.35)
        )
    },
    @{
        name = "Barbell Row"; rest = 90; muscle = "Back"
        muscles = @(
            (New-Muscle "upper-back" "primary" 1.0),
            (New-Muscle "lats" "secondary" 0.5),
            (New-Muscle "rear-delts" "secondary" 0.35),
            (New-Muscle "biceps" "secondary" 0.35)
        )
    },
    @{
        name = "Pull-Up"; rest = 90; muscle = "Back"
        muscles = @(
            (New-Muscle "lats" "primary" 1.0),
            (New-Muscle "biceps" "secondary" 0.35),
            (New-Muscle "upper-back" "secondary" 0.35)
        )
    },
    @{
        name = "Back Squat"; rest = 150; muscle = "Legs"
        muscles = @(
            (New-Muscle "quads" "primary" 1.0),
            (New-Muscle "glutes" "secondary" 0.5),
            (New-Muscle "hamstrings" "secondary" 0.35),
            (New-Muscle "lower-back" "secondary" 0.35)
        )
    },
    @{
        name = "Romanian Deadlift"; rest = 120; muscle = "Legs"
        muscles = @(
            (New-Muscle "hamstrings" "primary" 1.0),
            (New-Muscle "glutes" "secondary" 0.5),
            (New-Muscle "lower-back" "secondary" 0.35)
        )
    },
    @{
        name = "Plank"; kind = "timed"; rest = 60; muscle = "Core"
        muscles = @(
            (New-Muscle "abs" "primary" 1.0),
            (New-Muscle "obliques" "secondary" 0.5)
        )
    },
    @{
        name = "Stationary Bike"; kind = "cardio"; rest = $null; muscle = "Cardio"
        muscles = @(
            (New-Muscle "quads" "primary" 1.0),
            (New-Muscle "glutes" "secondary" 0.5),
            (New-Muscle "hamstrings" "secondary" 0.35),
            (New-Muscle "calves" "secondary" 0.35)
        )
    }
)

$existing = @(Invoke-Api Get "/exercises")
$byName = @{}
foreach ($ex in $existing) { $byName[$ex.name] = $ex }

foreach ($spec in $exerciseNames) {
    if ($byName.ContainsKey($spec.name)) {
        Write-Host "Exercise exists: $($spec.name) — updating muscle map"
        $updated = Invoke-Api Put "/exercises/$($byName[$spec.name].id)/muscles" @{
            muscles = $spec.muscles
        }
        $byName[$spec.name] = $updated
        continue
    }
    $created = Invoke-Api Post "/exercises" @{
        name = $spec.name
        kind = $spec.kind
        defaultRestSeconds = $spec.rest
        muscleGroup = $spec.muscle
        muscles = $spec.muscles
    }
    $byName[$spec.name] = $created
    Write-Host "Created exercise: $($spec.name)"
}

$regimens = @(Invoke-Api Get "/regimens")
$existingPpl = $regimens | Where-Object { $_.name -eq "Push / Pull / Legs" } | Select-Object -First 1
if ($existingPpl) {
    Write-Host "Regimen already exists: $($existingPpl.id)"
    $detail = Invoke-Api Get "/regimens/$($existingPpl.id)"
    $detail | ConvertTo-Json -Depth 6
    exit 0
}

$regimen = Invoke-Api Post "/regimens" @{
    name = "Push / Pull / Legs"
    description = "Sample 3-day split seeded for MinMax smoke tests."
    isActive = $true
}
Write-Host "Created regimen $($regimen.id)"

function Add-Day($Name, $Prescriptions) {
    $updated = Invoke-Api Post "/regimens/$($regimen.id)/days" @{ name = $Name; notes = $null }
    $day = $updated.days | Where-Object { $_.name -eq $Name } | Select-Object -First 1
    foreach ($rx in $Prescriptions) {
        $ex = $byName[$rx.exercise]
        $null = Invoke-Api Post "/regimens/$($regimen.id)/days/$($day.id)/exercises" @{
            exerciseId = $ex.id
            targetSets = $rx.sets
            targetReps = $rx.reps
            targetDurationSeconds = $rx.seconds
            targetDistanceMeters = $rx.meters
            targetWeight = $rx.weight
            targetRpe = $rx.rpe
            targetPercent1Rm = $rx.pct
            restSeconds = $rx.rest
            notes = $null
        }
    }
    Write-Host "Day ready: $Name"
}

Add-Day "Push A" @(
    @{ exercise = "Bench Press"; sets = 4; reps = 6; weight = 135; rpe = 8; pct = 75; rest = 120 },
    @{ exercise = "Overhead Press"; sets = 3; reps = 8; weight = 75; rpe = 7.5; pct = 65; rest = 90 }
)
Add-Day "Pull A" @(
    @{ exercise = "Barbell Row"; sets = 4; reps = 8; weight = 115; rpe = 8; pct = 70; rest = 90 },
    @{ exercise = "Pull-Up"; sets = 3; reps = 6; weight = $null; rpe = 8; pct = $null; rest = 90 }
)
Add-Day "Legs A" @(
    @{ exercise = "Back Squat"; sets = 4; reps = 5; weight = 185; rpe = 8; pct = 80; rest = 150 },
    @{ exercise = "Romanian Deadlift"; sets = 3; reps = 8; weight = 155; rpe = 7.5; pct = 70; rest = 120 },
    @{ exercise = "Plank"; sets = 3; seconds = 45; rpe = 8; rest = 60 },
    @{ exercise = "Stationary Bike"; sets = 1; seconds = 1200; meters = 8000; rpe = 6 }
)

$final = Invoke-Api Get "/regimens/$($regimen.id)"
Write-Host "Seed complete. Days=$($final.days.Count)"
$final | ConvertTo-Json -Depth 6
