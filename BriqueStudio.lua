-- Brique Pulse 2.0.0 • plugin local, aucune clé requise
local toolbar = plugin:CreateToolbar("Brique Pulse")
local toggle = toolbar:CreateButton("BriquePulsePanel", "Configurer les analyses", "", "Brique Pulse")
toggle.ClickableWhenViewportHidden = true
local info = DockWidgetPluginGuiInfo.new(Enum.InitialDockState.Right, false, false, 365, 530, 300, 410)
local panel = plugin:CreateDockWidgetPluginGuiAsync("BriquePulseStudio2", info)
panel.Title = "Brique Pulse"
toggle.Click:Connect(function() panel.Enabled = not panel.Enabled end)
local root = Instance.new("ScrollingFrame")
root.Size = UDim2.fromScale(1,1)
root.BackgroundColor3 = Color3.fromRGB(17,19,25)
root.AutomaticCanvasSize = Enum.AutomaticSize.Y
root.CanvasSize = UDim2.new()
root.ScrollBarThickness = 4
root.Parent = panel
local flow = Instance.new("UIListLayout")
flow.Padding = UDim.new(0,8)
flow.HorizontalAlignment = Enum.HorizontalAlignment.Center
flow.SortOrder = Enum.SortOrder.LayoutOrder
flow.Parent = root
local index = 0
local function row(kind,text,height)
    index = index + 1
    local element = Instance.new(kind)
    element.LayoutOrder = index
    element.Size = UDim2.new(1,-22,0,height)
    element.Font = Enum.Font.BuilderSans
    element.TextSize = 15
    element.TextWrapped = true
    element.TextColor3 = Color3.fromRGB(240,243,250)
    element.Text = text
    element.BorderSizePixel = 0
    element.BackgroundColor3 = kind == "TextButton" and Color3.fromRGB(48,106,197) or Color3.fromRGB(34,39,49)
    if kind == "TextBox" then element.ClearTextOnFocus = false end
    element.Parent = root
    return element
end
row("TextLabel","Univers "..game.GameId.."  /  Place "..game.PlaceId.."  /  Version "..game.PlaceVersion,54)
row("TextLabel","Nom du tunnel et étapes dans l’ordre, séparées par une virgule. Utilise des libellés fixes, sans donnée personnelle.",66)
local funnel = row("TextBox","Tutorial",34)
local labels = row("TextBox","Start,FirstTask,Complete",42)
row("TextLabel","Événements, codes d’erreur et produits autorisés (offres et achats)",44)
local events = row("TextBox","FirstMission,SyncFailed,StarterPack",38)
row("TextLabel","Le module mesure les zones, les départs et la version. Les autres événements nécessitent des appels depuis tes scripts serveur.",70)
local install = row("TextButton","Ajouter les scripts serveur",42)
local status = row("TextLabel","Aucun changement avant validation. Publication manuelle uniquement.",65)
local example = row("TextBox","Exemples d’appels disponibles après validation",120)
example.MultiLine = true
example.TextEditable = false
local source = [==[
local Players = game:GetService("Players")
local Analytics = game:GetService("AnalyticsService")
local Http = game:GetService("HttpService")
local Config = game:GetService("ConfigService")
local field = Enum.AnalyticsCustomFieldKeys.CustomField01.Name
local sessions, zones, arms, done, offers = {}, {}, {}, {}, {}
local Pulse = {}
local function log(player,name,label)
    local ok = pcall(function()
        Analytics:LogCustomEvent(player,name,1,{[field]=label})
    end)
    if not ok then warn("Brique Pulse: événement indisponible",name) end
end
local function zone(player)
    local char = player.Character
    local part = char and char:FindFirstChild("HumanoidRootPart")
    if not part then return zones[player] end
    local x = math.floor(part.Position.X/64)+4
    local z = math.floor(part.Position.Z/64)+4
    if x < 0 or x > 7 or z < 0 or z > 7 then zones[player] = nil return nil end
    zones[player] = x.."_"..z
    return zones[player]
end
function Pulse.Step(player,n)
    if not steps[n] then return false end
    if n == 1 then sessions[player] = {id=Http:GenerateGUID(false),last=0} end
    local s = sessions[player]
    if not s or n ~= s.last+1 then return false end
    local ok = pcall(function() Analytics:LogFunnelStepEvent(player,tunnel,s.id,n,steps[n]) end)
    if ok then s.last = n end
    return ok
end
function Pulse.Event(player,code)
    if allowed[code] then log(player,"BPEvent",code) end
end
function Pulse.Error(player,code)
    if allowed[code] then log(player,"BPError",code) end
end
-- Offre affichée au joueur (une fois par session et par produit), puis achat confirmé.
-- Appelle Purchase uniquement après la validation de l’achat par Roblox (ProcessReceipt ou fin d’achat réussie).
function Pulse.Offer(player,code)
    if not allowed[code] then return end
    offers[player] = offers[player] or {}
    if offers[player][code] then return end
    offers[player][code] = true
    log(player,"BPOffer",code)
end
function Pulse.Purchase(player,code)
    if allowed[code] then log(player,"BPPurchase",code) end
end
function Pulse.Variant(player)
    if arms[player] then return arms[player] end
    local ok,value = pcall(function()
        return Config:GetConfigForPlayerAsync(player):GetValue("PulseVariant")
    end)
    if not ok or (value ~= "A" and value ~= "B") or player.Parent ~= Players then return "A" end
    if not arms[player] then
        arms[player] = value
        log(player,"BPExposure",value)
    end
    return arms[player]
end
function Pulse.Success(player)
    if arms[player] and not done[player] then
        done[player] = true
        log(player,"BPSuccess",arms[player])
    end
end
local function joined(player)
    log(player,"BPBuild",tostring(game.PlaceId).."/"..tostring(game.PlaceVersion))
end
Players.PlayerAdded:Connect(joined)
for _,player in ipairs(Players:GetPlayers()) do joined(player) end
Players.PlayerRemoving:Connect(function(player)
    local last = zone(player)
    if last then log(player,"BPExit",last) end
    sessions[player], zones[player], arms[player], done[player], offers[player] = nil,nil,nil,nil,nil
end)
task.spawn(function()
    while task.wait(60) do
        for _,player in ipairs(Players:GetPlayers()) do
            local cell = zone(player)
            if cell then log(player,"BPZone",cell) end
        end
    end
end)
return Pulse
]==]
local function split(text)
    local list = {}
    for value in text:gmatch("[^,]+") do
        local name = value:match("^%s*(.-)%s*$")
        assert(name:match("^[%a][%w_ ]*$") and #name <= 32,"Libellé invalide (lettres simples, chiffres, espaces, 32 caractères max.)")
        table.insert(list,name)
    end
    return list
end
local preview
local function add()
    assert(not game:GetService("RunService"):IsRunning(),"Arrête le test avant l’installation.")
    local server = game:GetService("ServerScriptService")
    assert(not server:FindFirstChild("BriquePulse") and not server:FindFirstChild("BriqueStart"),"Scripts déjà présents. Aucun remplacement.")
    local names, steps, codes = split(funnel.Text), split(labels.Text), split(events.Text)
    assert(#names == 1 and #steps >= 2 and #steps <= 20 and #codes > 0,"Indique un tunnel, 2 à 20 étapes et un événement.")
    local parts = {"local tunnel = "..string.format("%q",names[1]),"local steps = {"}
    for _,v in ipairs(steps) do table.insert(parts,string.format("%q,",v)) end
    table.insert(parts,"}\nlocal allowed = {")
    for _,v in ipairs(codes) do table.insert(parts,string.format("[%q]=true,",v)) end
    table.insert(parts,"}\n")
    local body = table.concat(parts,"\n")..source
    if preview ~= body then
        preview = body
        status.Text = "Vérifie les doublons dans ton jeu. Ajout de BriquePulse et BriqueStart dans ServerScriptService, avec 9 noms d’événements possibles."
        install.Text = "Confirmer l’ajout au jeu ouvert"
        return
    end
    local module = Instance.new("ModuleScript")
    module.Name = "BriquePulse"
    module.Source = body
    local boot = Instance.new("Script")
    boot.Name = "BriqueStart"
    boot.Source = 'require(script.Parent:WaitForChild("BriquePulse"))'
    local history = game:GetService("ChangeHistoryService")
    local rec = history:TryBeginRecording("BriquePulseInstall","Ajouter Brique Pulse")
    assert(rec,"Historique Studio occupé.")
    module.Parent = server
    boot.Parent = server
    history:FinishRecording(rec,Enum.FinishRecordingOperation.Commit)
    status.Text = "Scripts ajoutés. Relie les étapes aux actions du joueur avant de publier."
    example.Text = 'local Pulse = require(game.ServerScriptService.BriquePulse)\nPulse.Step(player, 1)\nPulse.Event(player, "'..codes[1]..'")\nPulse.Offer(player, "'..codes[#codes]..'")\nPulse.Purchase(player, "'..codes[#codes]..'")\nlocal arm = Pulse.Variant(player)\nPulse.Success(player)'
    install.Text = "Installation terminée"
end
install.Activated:Connect(function()
    local ok,err = pcall(add)
    if not ok then status.Text = tostring(err) end
end)
