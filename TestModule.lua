-- Test du module BriquePulse (le code que le plugin installe dans le jeu) avec un faux Roblox.
-- Lancer : lua5.4 TestModule.lua BriqueStudio.lua
-- Faux Roblox minimal pour exécuter le module BriquePulse hors de Studio.
local calls, warnings = {}, {}
local function signal() local s={fns={}} function s:Connect(f) table.insert(self.fns,f) return {} end function s:Fire(...) for _,f in ipairs(self.fns) do f(...) end end return s end
local players = {list={}, PlayerAdded=signal(), PlayerRemoving=signal()}
function players:GetPlayers() return self.list end
function players:GetPlayerByUserId(id) for _,p in ipairs(self.list) do if p.UserId==id then return p end end end
local analytics = {}
function analytics:LogCustomEvent(player,name,value,fields) table.insert(calls,{"custom",player.Name,name,value,fields and fields.CustomField01}) end
function analytics:LogEconomyEvent(player,flow,currency,amount,balance,kind,item) table.insert(calls,{"economy",player.Name,flow,currency,amount,balance,kind,item}) end
function analytics:LogFunnelStepEvent(player,tunnel,id,n,name) table.insert(calls,{"funnel",player.Name,tunnel,n,name}) end
local market = {PromptGamePassPurchaseFinished=signal(), PromptProductPurchaseFinished=signal()}
local config = {variant="B"}
function config:GetConfigForPlayerAsync(p) local v=self.variant return {GetValue=function(_,k) return v end} end
local guid=0
local http = {GenerateGUID=function() guid=guid+1 return "g"..guid end}
local run = {IsStudio=function() return true end}
local services = {Players=players, AnalyticsService=analytics, HttpService=http, ConfigService=config, MarketplaceService=market, RunService=run}
game = {PlaceId=111, PlaceVersion=42, GetService=function(_,n) return assert(services[n],"service "..n) end}
Enum = {AnalyticsCustomFieldKeys={CustomField01={Name="CustomField01"}}, AnalyticsEconomyFlowType={Source="Source",Sink="Sink"}}
task = {spawn=function() end, wait=function() return false end}
warn = function(...) table.insert(warnings,table.concat({...}," ")) end
-- La sortie Studio du module est capturée ; le reste s’affiche normalement.
local traces, show = {}, print
print = function(first,...) if first == "Brique Pulse ·" then local t={} for i,v in ipairs({...}) do t[i]=tostring(v) end table.insert(traces,table.concat(t," ")) else show(first,...) end end
local function player(name,id,x,z)
  local p={Name=name,UserId=id,Parent=players}
  p.Character={FindFirstChild=function(_,n) return {Position={X=x or 0,Z=z or 0}} end}
  return p
end
local H = {traces=traces,calls=calls,warnings=warnings,players=players,market=market,config=config,player=player}
local prefix = 'local tunnel = "Tutorial"\nlocal steps = {"Start","FirstTask","Complete",}\nlocal allowed = {["FirstMission"]=true,["SyncFailed"]=true,["StarterPack"]=true,["CoinsCollected"]=true,}\nlocal cellSize, cx, cz = 64, 0, 0\n'
-- Le module est extrait tel quel du plugin : c’est le code réellement installé dans les jeux.
local plugin = assert(io.open(arg[1] or "BriqueStudio.lua")):read("a")
local src = assert(plugin:match("local source = %[==%[\n(.-)%]==%]"),"module introuvable dans le plugin")
local early = H.player("Early",1); table.insert(H.players.list, early)
local Pulse = assert(load(prefix..src,"module"))()
local fails, n = 0, 0
local function check(name,cond) n=n+1 if not cond then fails=fails+1 print("ÉCHEC  "..name) else print("ok     "..name) end end
local function last() return H.calls[#H.calls] end
local function count() return #H.calls end
check("BPBuild pour un joueur déjà présent", H.calls[1] and H.calls[1][3]=="BPBuild" and H.calls[1][5]=="111/42")
local p = H.player("Alex",2,100,-50); table.insert(H.players.list,p); H.players.PlayerAdded:Fire(p)
check("BPBuild à l’arrivée", last()[3]=="BPBuild" and last()[2]=="Alex")
-- Événements
local c=count(); Pulse.Event(p,"FirstMission"); check("Event déclaré", count()==c+1 and last()[3]=="BPEvent" and last()[5]=="FirstMission" and last()[4]==1)
Pulse.Event(p,"CoinsCollected",25); check("Event avec valeur", last()[4]==25)
check("Journal Studio de l’événement", H.traces[#H.traces]=="BPEvent CoinsCollected 25")
Pulse.Event(p,"CoinsCollected",0/0); check("Valeur NaN remplacée par 1", last()[4]==1)
Pulse.Event(p,"CoinsCollected","abc"); check("Valeur texte remplacée par 1", last()[4]==1)
c=count(); Pulse.Event(p,"Inconnu"); Pulse.Event(p,"Inconnu"); check("Code non déclaré ignoré", count()==c)
local w=0 for _,x in ipairs(H.warnings) do if x:find("Inconnu") then w=w+1 end end
check("Un seul avertissement par code non déclaré", w==1)
Pulse.Error(p,"SyncFailed"); check("Error", last()[3]=="BPError" and last()[5]=="SyncFailed")
-- Niveaux
c=count(); Pulse.Level(p,1); Pulse.Level(p,2); Pulse.Level(p,2); Pulse.Level(p,1); Pulse.Level(p,5)
check("Level : seulement les nouveaux maximums (1,2,5)", count()==c+3 and last()[5]=="5" and last()[4]==5)
c=count(); Pulse.Level(p,0); Pulse.Level(p,501); Pulse.Level(p,6.5); Pulse.Level(p,"abc"); Pulse.Level(p,nil)
check("Level : valeurs invalides ignorées", count()==c)
Pulse.Level(p,"7"); check("Level accepte un nombre en texte", last()[5]=="7")
-- Économie
Pulse.Earn(p,"Coins",50,150); check("Earn", last()[1]=="economy" and last()[3]=="Source" and last()[4]=="Coins" and last()[5]==50 and last()[6]==150 and last()[7]=="Gameplay" and last()[8]==nil)
Pulse.Spend(p,"Coins",100,50,"Shop","EpeeFeu"); check("Spend avec objet", last()[3]=="Sink" and last()[7]=="Shop" and last()[8]=="EpeeFeu")
Pulse.Spend(p,"Coins",10,40,"Nimporte"); check("Type inconnu remplacé par Gameplay", last()[7]=="Gameplay")
c=count(); Pulse.Earn(p,"Coins",0,10); Pulse.Earn(p,"Coins",-5,10); Pulse.Earn(p,"",5,10); Pulse.Earn(p,"Coins",5); Pulse.Earn(p,nil,5,10)
check("Économie : appels invalides ignorés", count()==c)
-- Tunnel
c=count(); check("Step 2 avant 1 refusé", Pulse.Step(p,2)==false and count()==c)
check("Step 1,2,3", Pulse.Step(p,1) and Pulse.Step(p,2) and Pulse.Step(p,3) and last()[1]=="funnel" and last()[4]==3 and last()[5]=="Complete")
check("Step hors tunnel refusé", Pulse.Step(p,4)==false)
-- Offres et achats
c=count(); Pulse.Offer(p,"StarterPack"); Pulse.Offer(p,"StarterPack"); check("Offer une fois par session", count()==c+1 and last()[3]=="BPOffer")
Pulse.Purchase(p,"StarterPack"); check("Purchase", last()[3]=="BPPurchase")
c=count(); Pulse.Purchase(p,"Autre"); check("Purchase non déclaré ignoré", count()==c)
H.market.PromptGamePassPurchaseFinished:Fire(p,123,true); check("Achat de passe automatique", last()[5]=="Pass 123")
c=count(); H.market.PromptGamePassPurchaseFinished:Fire(p,123,false); check("Passe non acheté ignoré", count()==c)
H.market.PromptProductPurchaseFinished:Fire(2,456,true); check("Achat de produit automatique", last()[5]=="Produit 456")
-- A/B
check("Variant B", Pulse.Variant(p)=="B" and last()[3]=="BPExposure")
c=count(); Pulse.Variant(p); check("Exposition comptée une fois", count()==c)
Pulse.Success(p); Pulse.Success(p); check("Succès compté une fois", last()[3]=="BPSuccess" and count()==c+1)
H.config.variant="Z"; local q=H.player("Sam",3); q.Parent=H.players; check("Variante invalide → A sans exposition", Pulse.Variant(q)=="A")
-- Départ et zone
c=count(); H.players.PlayerRemoving:Fire(p); check("BPExit à la sortie (case 5_3)", count()==c+1 and last()[3]=="BPExit" and last()[5]=="5_3")
Pulse.Level(p,1); check("Niveaux remis à zéro après départ", last()[5]=="1")
print(("\n%d tests, %d échec(s)"):format(n,fails))
os.exit(fails==0 and 0 or 1)
