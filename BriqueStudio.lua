-- Brique Pulse 3.2.0 • plugin local, aucune clé requise
local toolbar = plugin:CreateToolbar("Brique Pulse")
local toggle = toolbar:CreateButton("BriquePulsePanel", "Configurer les analyses", "", "Brique Pulse")
toggle.ClickableWhenViewportHidden = true
local info = DockWidgetPluginGuiInfo.new(Enum.InitialDockState.Right, false, false, 365, 530, 300, 410)
local panel = plugin:CreateDockWidgetPluginGuiAsync("BriquePulseStudio2", info)
panel.Title = "Brique Pulse"
toggle.Click:Connect(function() panel.Enabled = not panel.Enabled end)
local root = Instance.new("ScrollingFrame")
root.Size = UDim2.fromScale(1,1)
root.BackgroundColor3 = Color3.fromRGB(19,18,17)
root.BorderSizePixel = 0
root.AutomaticCanvasSize = Enum.AutomaticSize.Y
root.CanvasSize = UDim2.new()
root.ScrollBarThickness = 4
root.Parent = panel
local flow = Instance.new("UIListLayout")
flow.Padding = UDim.new(0,8)
local pad = Instance.new("UIPadding")
pad.PaddingTop = UDim.new(0,12)
pad.PaddingBottom = UDim.new(0,16)
pad.Parent = root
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
    element.TextColor3 = kind == "TextLabel" and Color3.fromRGB(156,150,141) or Color3.fromRGB(236,232,225)
    element.Text = text
    element.BorderSizePixel = 0
    element.TextXAlignment = kind == "TextButton" and Enum.TextXAlignment.Center or Enum.TextXAlignment.Left
    if kind == "TextButton" then
        element.BackgroundColor3 = Color3.fromRGB(217,98,59)
        element.TextColor3 = Color3.fromRGB(255,246,240)
        element.Font = Enum.Font.BuilderSansBold
    elseif kind == "TextBox" then
        element.BackgroundColor3 = Color3.fromRGB(36,34,31)
        local stroke = Instance.new("UIStroke")
        stroke.Color = Color3.fromRGB(45,42,39)
        stroke.ApplyStrokeMode = Enum.ApplyStrokeMode.Border
        stroke.Parent = element
    else
        element.BackgroundTransparency = 1
    end
    local corner = Instance.new("UICorner")
    corner.CornerRadius = UDim.new(0,6)
    corner.Parent = element
    local inset = Instance.new("UIPadding")
    inset.PaddingLeft = UDim.new(0,10)
    inset.PaddingRight = UDim.new(0,10)
    inset.Parent = element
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
local detect = row("TextButton","Détecter dans mes scripts",34)
detect.BackgroundColor3 = Color3.fromRGB(43,41,38)
detect.TextColor3 = Color3.fromRGB(236,232,225)
row("TextLabel","Carte du jeu : taille d’une case en studs, puis centre X et Z. La grille fait 8 × 8 cases : avec 64, elle couvre 512 studs.",58)
local area = row("TextBox","64, 0, 0",34)
row("TextLabel","Le module mesure les zones, les départs et la version. Les autres événements nécessitent des appels depuis tes scripts serveur.",70)
local install = row("TextButton","Ajouter les scripts serveur",42)
local verify = row("TextButton","Vérifier l’installation",34)
verify.BackgroundColor3 = Color3.fromRGB(43,41,38)
verify.TextColor3 = Color3.fromRGB(236,232,225)
local status = row("TextLabel","Aucun changement avant validation. Publication manuelle uniquement.",65)
status.AutomaticSize = Enum.AutomaticSize.Y
local example = row("TextBox","Exemples d’appels disponibles après validation",120)
example.MultiLine = true
example.TextEditable = false
local source = [==[
local Players = game:GetService("Players")
local Analytics = game:GetService("AnalyticsService")
local Http = game:GetService("HttpService")
local Config = game:GetService("ConfigService")
local Market = game:GetService("MarketplaceService")
-- Dans Studio, chaque envoi est aussi écrit dans la sortie : tu vérifies tes appels sans publier.
local studio = false
pcall(function() studio = game:GetService("RunService"):IsStudio() end)
local function trace(...) if studio then print("Brique Pulse ·",...) end end
local field = Enum.AnalyticsCustomFieldKeys.CustomField01.Name
local sessions, zones, arms, done, offers, levels = {}, {}, {}, {}, {}, {}
local Pulse = {}
-- value : nombre facultatif (pièces gagnées, durée, score…), additionné et moyenné par Roblox.
local function log(player,name,label,value)
    if type(value) ~= "number" or value ~= value or value == math.huge or value == -math.huge then value = 1 end
    local ok = pcall(function()
        Analytics:LogCustomEvent(player,name,value,{[field]=label})
    end)
    if ok then trace(name,label,value) else warn("Brique Pulse: événement indisponible",name) end
end
local function zone(player)
    local char = player.Character
    local part = char and char:FindFirstChild("HumanoidRootPart")
    if not part then return zones[player] end
    local x = math.floor((part.Position.X-cx)/cellSize)+4
    local z = math.floor((part.Position.Z-cz)/cellSize)+4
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
    if ok then s.last = n; trace("étape",n,steps[n]) end
    return ok
end
-- Un code absent de la liste du plugin est ignoré : un avertissement unique le signale dans la sortie.
local warned = {}
local function declared(code)
    if allowed[code] then return true end
    if not warned[code] then
        warned[code] = true
        warn("Brique Pulse: code non déclaré, ajoute-le dans le plugin puis mets à jour les scripts :",tostring(code))
    end
    return false
end
-- Pulse.Event(player, "BossDefeated") ou, avec une valeur, Pulse.Event(player, "CoinsCollected", 25).
function Pulse.Event(player,code,value)
    if declared(code) then log(player,"BPEvent",code,value) end
end
-- Progression : niveau atteint (entier de 1 à 500), envoyé seulement quand il dépasse le précédent de la session.
function Pulse.Level(player,level)
    level = tonumber(level)
    if not level or level < 1 or level > 500 or level % 1 ~= 0 then return end
    if levels[player] and level <= levels[player] then return end
    levels[player] = level
    log(player,"BPLevel",tostring(level),level)
end
-- Économie : gains (Earn) et dépenses (Spend) d’une monnaie du jeu. amount > 0, balance = solde après l’opération.
-- kind : "Gameplay" (par défaut), "Shop", "IAP", "TimedReward", "Onboarding" ou "ContextualPurchase". item : nom d’objet facultatif.
local kinds = {Gameplay=true, Shop=true, IAP=true, TimedReward=true, Onboarding=true, ContextualPurchase=true}
local function economy(player,flow,currency,amount,balance,kind,item)
    if type(currency) ~= "string" or currency == "" or type(amount) ~= "number" or amount <= 0 or type(balance) ~= "number" then
        warn("Brique Pulse: économie ignorée, utilise Pulse.Earn(player, \"Coins\", montant, solde)")
        return
    end
    if not kinds[kind] then kind = "Gameplay" end
    local ok = pcall(function()
        if type(item) == "string" and item ~= "" then
            Analytics:LogEconomyEvent(player,flow,currency,amount,balance,kind,item)
        else
            Analytics:LogEconomyEvent(player,flow,currency,amount,balance,kind)
        end
    end)
    if ok then trace(flow == Enum.AnalyticsEconomyFlowType.Source and "gain" or "dépense",currency,amount,"solde",balance)
    else warn("Brique Pulse: événement d’économie indisponible",currency) end
end
function Pulse.Earn(player,currency,amount,balance,kind,item)
    economy(player,Enum.AnalyticsEconomyFlowType.Source,currency,amount,balance,kind,item)
end
function Pulse.Spend(player,currency,amount,balance,kind,item)
    economy(player,Enum.AnalyticsEconomyFlowType.Sink,currency,amount,balance,kind,item)
end
function Pulse.Error(player,code)
    if declared(code) then log(player,"BPError",code) end
end
-- Offre affichée au joueur (une fois par session et par produit), puis achat confirmé.
-- Appelle Purchase uniquement après la validation de l’achat par Roblox (ProcessReceipt ou fin d’achat réussie).
-- Codes automatiques des achats Roblox : « Pass 123 » (passe de jeu) et « Produit 456 » (produit développeur).
local function known(code)
    return allowed[code] or (type(code) == "string" and (code:match("^Pass %d+$") or code:match("^Produit %d+$"))) ~= nil
end
function Pulse.Offer(player,code)
    if not known(code) then return end
    offers[player] = offers[player] or {}
    if offers[player][code] then return end
    offers[player][code] = true
    log(player,"BPOffer",code)
end
function Pulse.Purchase(player,code)
    if known(code) then log(player,"BPPurchase",code) end
end
-- Achats suivis automatiquement, sans appel dans tes scripts. Un achat de produit
-- confirmé ici peut encore échouer dans ProcessReceipt : la mesure reste indicative.
Market.PromptGamePassPurchaseFinished:Connect(function(player,id,bought)
    if bought then log(player,"BPPurchase","Pass "..tostring(id)) end
end)
pcall(function()
    Market.PromptProductPurchaseFinished:Connect(function(userId,id,bought)
        local player = Players:GetPlayerByUserId(userId)
        if bought and player then log(player,"BPPurchase","Produit "..tostring(id)) end
    end)
end)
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
    sessions[player], zones[player], arms[player], done[player], offers[player], levels[player] = nil,nil,nil,nil,nil,nil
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
local function readArea(text)
    local nums = {}
    for value in text:gmatch("[^,]+") do table.insert(nums,tonumber((value:gsub("%s",""))) ) end
    local size, x, z = nums[1], nums[2] or 0, nums[3] or 0
    assert(#nums >= 1 and #nums <= 3 and size and x and z,"Carte : indique la taille d’une case, puis éventuellement le centre X et Z.")
    assert(size >= 8 and size <= 2048,"Carte : taille d’une case entre 8 et 2048 studs.")
    assert(math.abs(x) <= 100000 and math.abs(z) <= 100000,"Carte : centre hors limites.")
    return size, x, z
end
-- Relit les réglages d’un module déjà installé par ce plugin (toutes versions).
local function parse(src)
    local tunnel = src:match('^local tunnel = "([^"]*)"')
    local s = src:match("local steps = {(.-)}")
    local a = src:match("local allowed = {(.-)}")
    if not tunnel or not s or not a then return nil end
    local cfg = {tunnel=tunnel, steps={}, codes={}}
    for v in s:gmatch('"([^"]*)"') do table.insert(cfg.steps,v) end
    for v in a:gmatch('%["([^"]*)"%]') do table.insert(cfg.codes,v) end
    local size, cx, cz = src:match("local cellSize, cx, cz = ([%d%.]+), (%-?[%d%.]+), (%-?[%d%.]+)")
    cfg.size, cfg.cx, cfg.cz = tonumber(size) or 64, tonumber(cx) or 0, tonumber(cz) or 0
    return cfg
end
local server = game:GetService("ServerScriptService")
local function existing()
    local module = server:FindFirstChild("BriquePulse")
    if module and module:IsA("ModuleScript") then return module, parse(module.Source) end
    return module, nil
end
do
    local module, cfg = existing()
    if cfg then
        funnel.Text = cfg.tunnel
        labels.Text = table.concat(cfg.steps,",")
        events.Text = table.concat(cfg.codes,",")
        area.Text = tostring(cfg.size)..", "..tostring(cfg.cx)..", "..tostring(cfg.cz)
        install.Text = "Mettre à jour les scripts (réglages conservés)"
        status.Text = "Brique Pulse est déjà installé. Tes réglages ont été relus : vérifie-les puis mets à jour."
    elseif module then
        install.Text = "Scripts existants non reconnus"
        status.Text = "Un script BriquePulse existe mais n’a pas été créé par ce plugin. Aucun remplacement."
    end
end
-- Cherche dans les scripts du jeu les codes passés à Pulse.Event, Error, Offer et Purchase,
-- puis les ajoute à la liste sans retirer ceux déjà saisis.
-- Codes passés à Pulse.Event, Error, Offer et Purchase dans un script.
local methods = {"Event","Error","Offer","Purchase"}
local function codesIn(src)
    local list = {}
    for _,method in ipairs(methods) do
        for code in src:gmatch("[%w_]+%."..method.."%s*%(%s*[^,%)]-,%s*[\"']([^\"']+)[\"']") do
            table.insert(list,code)
        end
    end
    return list
end
local function sources()
    local list = {}
    for _,item in ipairs(game:GetDescendants()) do
        if item:IsA("LuaSourceContainer") and item.Name ~= "BriquePulse" then
            local ok, src = pcall(function() return item.Source end)
            if ok and type(src) == "string" and src:find("Pulse",1,true) then table.insert(list,{item=item,src=src}) end
        end
    end
    return list
end
local function scan()
    local found, seen, order, scripts = 0, {}, {}, 0
    for v in events.Text:gmatch("[^,]+") do
        local name = v:match("^%s*(.-)%s*$")
        if name ~= "" and not seen[name] then seen[name] = true; table.insert(order,name) end
    end
    local before = #order
    for _,entry in ipairs(sources()) do
        local codes = codesIn(entry.src)
        for _,code in ipairs(codes) do
            if code:match("^[%a][%w_ ]*$") and #code <= 32 and not seen[code] then
                seen[code] = true; table.insert(order,code)
            end
        end
        if #codes > 0 then scripts = scripts + 1 end
    end
    found = #order - before
    events.Text = table.concat(order,",")
    if found == 0 then
        status.Text = scripts == 0 and "Aucun appel Pulse.Event, Error, Offer ou Purchase trouvé dans tes scripts."
            or "Tous les codes utilisés dans tes scripts sont déjà dans la liste."
    else
        status.Text = found.." code(s) ajouté(s) depuis "..scripts.." script(s). Vérifie la liste puis valide l’installation."
    end
end
-- Bilan de l’installation : module, script de démarrage, appels et codes oubliés.
local function check()
    local lines, problems = {}, 0
    local function say(ok,text) table.insert(lines,(ok and "✓ " or "✗ ")..text); if not ok then problems = problems + 1 end end
    local module, cfg = existing()
    say(cfg ~= nil, module and (cfg and "Module BriquePulse présent dans ServerScriptService" or "Module BriquePulse non reconnu") or "Module BriquePulse absent : clique sur Ajouter les scripts serveur")
    local boot = server:FindFirstChild("BriqueStart")
    local bootOk = boot and boot:IsA("Script") and not boot.Disabled and boot.Source:find("BriquePulse",1,true) ~= nil
    say(bootOk == true, bootOk and "Script BriqueStart actif" or "Script BriqueStart absent ou désactivé : les zones et départs ne seront pas mesurés")
    if not cfg then status.Text = table.concat(lines,"\n"); return end
    local allowed, used, unknown, calls, scripts, stepCalls = {}, {}, {}, 0, 0, 0
    for _,code in ipairs(cfg.codes) do allowed[code] = true end
    for _,entry in ipairs(sources()) do
        local codes = codesIn(entry.src)
        local _, steps = entry.src:gsub("[%w_]+%.Step%s*%(","")
        stepCalls = stepCalls + steps
        if #codes > 0 or steps > 0 then scripts = scripts + 1 end
        for _,code in ipairs(codes) do
            calls = calls + 1; used[code] = true
            if not allowed[code] and not unknown[code] then unknown[code] = true; table.insert(unknown,code) end
        end
    end
    say(calls + stepCalls > 0, calls + stepCalls > 0 and (calls + stepCalls).." appel(s) Pulse dans "..scripts.." script(s)" or "Aucun appel Pulse dans tes scripts : seules les zones, départs, versions et achats sont mesurés")
    say(#unknown == 0, #unknown == 0 and "Tous les codes utilisés sont déclarés" or "Codes utilisés mais non déclarés (ignorés en jeu) : "..table.concat(unknown,", ").." → Détecter dans mes scripts, puis mettre à jour")
    if stepCalls == 0 then table.insert(lines,"• Tunnel "..cfg.tunnel.." : aucun Pulse.Step trouvé, il restera vide") end
    local idle = {}
    for _,code in ipairs(cfg.codes) do if not used[code] then table.insert(idle,code) end end
    if #idle > 0 then table.insert(lines,"• Déclarés mais jamais appelés : "..table.concat(idle,", ")) end
    table.insert(lines,problems == 0 and "Tout est prêt. Lance un test (F5) : chaque envoi s’affiche dans la sortie. Les chiffres arrivent dans Brique Pulse après publication." or problems.." point(s) à corriger.")
    status.Text = table.concat(lines,"\n")
end
verify.Activated:Connect(function()
    local ok,err = pcall(check)
    if not ok then status.Text = "Vérification impossible : "..tostring(err) end
end)
detect.Activated:Connect(function()
    local ok,err = pcall(scan)
    if not ok then status.Text = "Analyse impossible : "..tostring(err) end
end)
local preview
local function add()
    assert(not game:GetService("RunService"):IsRunning(),"Arrête le test avant l’installation.")
    local module, old = existing()
    assert(not module or old,"Script BriquePulse non reconnu. Aucun remplacement.")
    local names, steps, codes = split(funnel.Text), split(labels.Text), split(events.Text)
    assert(#names == 1 and #steps >= 2 and #steps <= 20 and #codes > 0,"Indique un tunnel, 2 à 20 étapes et un événement.")
    local size, cx, cz = readArea(area.Text)
    local parts = {"local tunnel = "..string.format("%q",names[1]),"local steps = {"}
    for _,v in ipairs(steps) do table.insert(parts,string.format("%q,",v)) end
    table.insert(parts,"}\nlocal allowed = {")
    for _,v in ipairs(codes) do table.insert(parts,string.format("[%q]=true,",v)) end
    table.insert(parts,"}")
    table.insert(parts,"local cellSize, cx, cz = "..size..", "..cx..", "..cz.."\n")
    local body = table.concat(parts,"\n")..source
    if preview ~= body then
        preview = body
        status.Text = module and "Le module BriquePulse sera remplacé par la nouvelle version avec ces réglages. Tes appels Pulse.* restent valables. Annulable avec Ctrl+Z."
            or "Vérifie les doublons dans ton jeu. Ajout de BriquePulse et BriqueStart dans ServerScriptService, avec 10 noms d’événements possibles."
        install.Text = module and "Confirmer la mise à jour" or "Confirmer l’ajout au jeu ouvert"
        return
    end
    local history = game:GetService("ChangeHistoryService")
    local rec = history:TryBeginRecording("BriquePulseInstall",module and "Mettre à jour Brique Pulse" or "Ajouter Brique Pulse")
    assert(rec,"Historique Studio occupé.")
    local ok, err = pcall(function()
        if module then
            module.Source = body
        else
            module = Instance.new("ModuleScript")
            module.Name = "BriquePulse"
            module.Source = body
            module.Parent = server
        end
        if not server:FindFirstChild("BriqueStart") then
            local boot = Instance.new("Script")
            boot.Name = "BriqueStart"
            boot.Source = 'require(script.Parent:WaitForChild("BriquePulse"))'
            boot.Parent = server
        end
    end)
    history:FinishRecording(rec,ok and Enum.FinishRecordingOperation.Commit or Enum.FinishRecordingOperation.Cancel)
    assert(ok,err)
    preview = nil
    status.Text = old and "Scripts mis à jour. Publie le jeu pour appliquer la nouvelle version." or "Scripts ajoutés. Relie les étapes aux actions du joueur avant de publier."
    example.Text = 'local Pulse = require(game.ServerScriptService.BriquePulse)\nPulse.Step(player, 1)\nPulse.Event(player, "'..codes[1]..'")\nPulse.Offer(player, "'..codes[#codes]..'")\nPulse.Purchase(player, "'..codes[#codes]..'")\nPulse.Level(player, 5)\nPulse.Earn(player, "Coins", 50, solde)\nPulse.Spend(player, "Coins", 200, solde, "Shop", "EpeeFeu")\n-- Achats de passes et produits : suivis automatiquement'
    install.Text = old and "Mise à jour terminée" or "Installation terminée"
end
install.Activated:Connect(function()
    local ok,err = pcall(add)
    if not ok then status.Text = tostring(err) end
end)
