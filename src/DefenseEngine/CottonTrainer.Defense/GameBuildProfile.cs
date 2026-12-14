using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer.Defense;

public static class GameBuildProfile
{
	private sealed record CachedProcessMetadata(long BirthTicks, bool IsCandidate);

	private static readonly ConcurrentDictionary<int, CachedProcessMetadata> ProcessMetadataCache = new ConcurrentDictionary<int, CachedProcessMetadata>();

	public const string DisplayVersion = "GoWR-6685700 · Build 18979360";

	public const int ImageSize = 110977024;

	public const ulong PlayerGlobalRva = 96019504uL;

	private static readonly (int Rva, byte[] Bytes)[] Anchors = new(int, byte[])[188]
	{
		(8557568, Convert.FromHexString("40534881EC50010000488B053804FD014833C448")),
		(10484144, Convert.FromHexString("40534883EC30488BD90F29742420488B49080F28")),
		(6673904, Convert.FromHexString("488B415048C1E823A8017454488B81A000000048")),
		(4068816, Convert.FromHexString("F30F584970488B0148FFA0C8000000")),
		(6659792, Convert.FromHexString("F30F114970C3")),
		(4038140, Convert.FromHexString("803D522F630300")),
		(14685572, Convert.FromHexString("F30F103D2CEA9702")),
		(5805904, Convert.FromHexString("4883EC284C8BC1BA020000004881C170010000E828310800")),
		(3738832, Convert.FromHexString("4C8B0581C06703448B15B2DE24064C63")),
		(4095248, Convert.FromHexString("48895C241048896C2418488974242041")),
		(5837072, Convert.FromHexString("0FB64116A8027410A8017509803D32BC")),
		(15015712, Convert.FromHexString("488BD1488B8900010000E921F7FFFFCC")),
		(6173328, Convert.FromHexString("40534883EC20488BC2488BD933D24889")),
		(13897056, Convert.FromHexString("48895C24084889542410574883EC20488B442450488BD948")),
		(6234800, Convert.FromHexString("80790801F30F1005B814B8017404488B49284885C9742A66")),
		(6237696, Convert.FromHexString("48895C24184889742420574881ECC0000000")),
		(10191616, Convert.FromHexString("48895C240848896C24104889742418574883EC20")),
		(13930224, Convert.FromHexString("48895C24084889742410574883EC20488BFA")),
		(11785456, Convert.FromHexString("488B41604C8BC18B8888000000488BC2413388C000000089")),
		(11580160, Convert.FromHexString("4883EC180F2934244C8BC183FA017513803D")),
		(11580464, Convert.FromHexString("488BC44889581848897020574881ECC00000")),
		(14060192, Convert.FromHexString("4C8BDC53574881EC28010000488B05950DA90148")),
		(11740912, Convert.FromHexString("48895C240848896C2410488974241848897C2420")),
		(11765392, Convert.FromHexString("405556415541564157488DAC24F0F3FFFF4881EC")),
		(11773568, Convert.FromHexString("4885D2742F4C8D81F0100000498B00493BC07420")),
		(9553200, Convert.FromHexString("48895C2408574883EC20488BFA488BD94885")),
		(13389328, Convert.FromHexString("48895C242048894C24085556574154415541")),
		(11776480, Convert.FromHexString("488BC44889581048896818565741544155415748")),
		(13917040, Convert.FromHexString("488BC4488958105556574154415541564157488D68884881")),
		(13933152, Convert.FromHexString("488BC44889581048897018574881EC200100000F2970E80F")),
		(13929344, Convert.FromHexString("48895C24104889742418574883EC20498B5818488BF9488D")),
		(13946400, Convert.FromHexString("405553565741554157488DAC2448FEFFFF4881ECB8020000")),
		(4103200, Convert.FromHexString("E91B7F2200CCCCCCCCCCCCCCCCCCCCCCE94B7F2200CCCCCC")),
		(3890384, Convert.FromHexString("33C048C74108FFFFFFFF48890189411448894120884130C7")),
		(11911376, Convert.FromHexString("48895C240848897C2410488B054F3FE602440FB6DA440FB6")),
		(6173632, Convert.FromHexString("4883EC280FB601F6D0A8017573488B0948B800000000C00F")),
		(13118848, Convert.FromHexString("48895C242055565741544155415641574881EC90000000")),
		(11783744, Convert.FromHexString("48895C241848896C2420574883EC204C63595033DB488BF9")),
		(10243888, Convert.FromHexString("48895C2408574883EC20488BF9488BDA488B890065000048")),
		(11911600, Convert.FromHexString("40574883EC20488BFA483BCA74444885C9743F4885D2743A")),
		(12830256, Convert.FromHexString("48895C24084889742410574883EC20488BF1488B4908488B")),
		(11911696, Convert.FromHexString("48895C240848896C2410488974241848897C242041564883")),
		(10191200, Convert.FromHexString("CFF30F101D577EDC02F30F101503B67B010F28CE")),
		(10195152, Convert.FromHexString("488BC44889580848896810488970184889782041")),
		(4103856, Convert.FromHexString("4883EC38488B4424684C8BD1410F10190F5C1A0F")),
		(13691408, Convert.FromHexString("48895C241048896C24184889742420574883EC20")),
		(14065632, Convert.FromHexString("4053574154415641574883EC304C8BF9C701FFFFFFFF488D")),
		(11743792, Convert.FromHexString("40534883EC20488BD94885C9744780791C11753748837958")),
		(11743904, Convert.FromHexString("40534883EC20488BD94885C9744780791C11753748837958")),
		(11744480, Convert.FromHexString("40534883EC20488BD94885C9744F80791C11753B48837958")),
		(10191201, Convert.FromHexString("F30F101D577EDC02F30F101503B67B010F28CE488BCF")),
		(13914576, Convert.FromHexString("48895C2408574883EC30488BFA488BD9E88B1D0000488BD7")),
		(13928560, Convert.FromHexString("488D05518C0C01C7410800000000488901488BC1C3CCCCCC")),
		(13928528, Convert.FromHexString("488D05A98C0C0148890133C04889410848894110488BC1C3")),
		(13928496, Convert.FromHexString("488D05018D0C0148890133C0488941084889411089411848")),
		(13927776, Convert.FromHexString("48895C240848896C2410488974241857415641574883EC20")),
		(11785504, Convert.FromHexString("48895C2408488974241048897C24184C897424204157488B")),
		(11804192, Convert.FromHexString("40534883EC200FB6D9E8E2A40D000FB6D3488BC84883C4205B")),
		(3900160, Convert.FromHexString("488B8188000000450FB6C849C1E105410F280401")),
		(6349616, Convert.FromHexString("4885C97422488B15CC0D87044885D274160FB741")),
		(3902160, Convert.FromHexString("488B819000000080786000740C80B8D000000000")),
		(3902512, Convert.FromHexString("488B41684885C074150F1F800000000038503274")),
		(14260848, Convert.FromHexString("48895C240848896C241048897424185741564157")),
		(11769248, Convert.FromHexString("488BC1C3CCCCCCCCCCCCCCCCCCCCCCCC488B8160")),
		(3946194, Convert.FromHexString("488B0557ED7C054885C00F8462030000488B7808488D542440488BCF488B87F8")),
		(14258336, Convert.FromHexString("4C8BDC5641554881EC28010000488B059407A6014833C448898424E000000049")),
		(14685472, Convert.FromHexString("4053565741564883EC780F297C2450488BF9488B4908440F294C2440440F2954")),
		(10217632, Convert.FromHexString("33DB48890A")),
		(10217835, Convert.FromHexString("8B41484C8D7108")),
		(10217920, Convert.FromHexString("498B36488D4C245041B101488BD54C8B8628010000")),
		(10218165, Convert.FromHexString("4C8BC341C6852B07000001498BD5488BCF")),
		(10218045, Convert.FromHexString("895C2434C74424300000803F488D4424304C8D4C24344889442420488D4C2438")),
		(10217991, Convert.FromHexString("F30F10BE8C000000410F28C0F30F59869C000000410F28F2F30F5E86980000")),
		(10218077, Convert.FromHexString("440FB7870E0100000FB7970C010000E8AF422C00")),
		(10198514, Convert.FromHexString("41C7842414060000FFFFFFFF498BCEE87A4A0000498B5608")),
		(10217600, Convert.FromHexString("405355565741554881ECE0010000488B05B3AFE3014833C4")),
		(10404408, Convert.FromHexString("498BCE0F1187600A0000F30F1085A00100000F118F700A0000F30F118720080000888724080000E81CEE2300")),
		(12759168, Convert.FromHexString("488B010F10020F1180E0030000C3")),
		(13973504, Convert.FromHexString("4883EC38488B4424684889442428488B4424604889442420E8E3FCFFFF")),
		(11745168, Convert.FromHexString("48895C240848896C24184889742420574883EC20")),
		(11570704, Convert.FromHexString("0FB681501100004533C084C074264C8B12448BC8")),
		(9554064, Convert.FromHexString("40534883EC600F297C2440488BD9440F29442430")),
		(6350976, Convert.FromHexString("40555356488DAC2450FEFFFF4881ECB002000048")),
		(6173184, Convert.FromHexString("40534883EC20488BD94885D274188B82EC010000")),
		(13907968, Convert.FromHexString("4C8BDC555657498DAB98FBFFFF4881EC50050000")),
		(10306880, Convert.FromHexString("48895C2408574883EC30498BD80F29742420488B")),
		(10306992, Convert.FromHexString("488BC44889580848896818565741564881EC5001")),
		(13551376, Convert.FromHexString("48895C24084889742410574883EC3048C7020000")),
		(13550624, Convert.FromHexString("405556574883EC20488BF1418BE8488B09488BFA")),
		(13551280, Convert.FromHexString("48895C2408574883EC20488B12488BF9BBFFFFFF")),
		(11792448, Convert.FromHexString("48895C24084C635950488BD94D85DB7E514533C9")),
		(13126484, Convert.FromHexString("48898710030000E9FEF2FFFF498B40184885C074")),
		(11782288, Convert.FromHexString("48898770010000488B8670080000488987480100")),
		(11782372, Convert.FromHexString("668987A40100000FBE86590500008987A0000000")),
		(11552704, Convert.FromHexString("4C8BDC4D894B204989531049894B0841554881EC")),
		(13287776, Convert.FromHexString("48895C24084889742410574883EC30488BFA4963")),
		(10266960, Convert.FromHexString("488BC1488B89006500004885C9741A488B500848")),
		(5258544, Convert.FromHexString("488D81000F0000C3")),
		(3594666, Convert.FromHexString("488D0D0F402002")),
		(6173776, Convert.FromHexString("4883EC28E867FFFFFF4885C07412488B80980100004885C07406837814027402")),
		(12939456, Convert.FromHexString("488B81D80200008B0D7BD73705488BD048C1EA3B483BD1752D488BC8488D15")),
		(12942960, Convert.FromHexString("4C8BDC564883EC70488B05C919BA014833C44889442460488B8198020000488B")),
		(12935184, Convert.FromHexString("4488AE86020000")),
		(12939997, Convert.FromHexString("E8FE840000")),
		(12974083, Convert.FromHexString("80B98602000000488BF10F85E8")),
		(12975566, Convert.FromHexString("F30F5ED00F2F5424400F87960100004532FFC6868602000001")),
		(4102896, Convert.FromHexString("488BC4535556574881EC980100000F2970C80F2978B8488B")),
		(4103216, Convert.FromHexString("E94B7F2200CCCCCCCCCCCCCCCCCCCCCCE94B8D2200CCCCCC")),
		(10267024, Convert.FromHexString("488BC1488B89006500004885C9741A488B50084885D27411")),
		(3829968, Convert.FromHexString("0FB7C141B8FF0300008BD0664123C8C1EA0A83E21FC1E010")),
		(13118448, Convert.FromHexString("48895C2408574883EC50488BF90F297424400FB7CA0F297C")),
		(13131568, Convert.FromHexString("48895C2410574883EC200FB64240488BDA488BF9A8047407")),
		(13121536, Convert.FromHexString("48895C240848896C2410488974241848897C242041544156")),
		(14256832, Convert.FromHexString("48895C24084889742410574883EC208BDA488BF1F6C2017425")),
		(11795120, Convert.FromHexString("4885D20F84130200004C8BDC56574881ECA8000000410F2973C8")),
		(10216608, Convert.FromHexString("488954241055535741564157488BEC4883EC70488BD9488B")),
		(6343888, Convert.FromHexString("40534883EC20488BD941FEC8410FB6C0488D8A700100004C")),
		(9984480, Convert.FromHexString("40534883EC2083791402488BD90F84ED000000E8F8000000")),
		(10005760, Convert.FromHexString("85D278153B91080200007D0D4863C248C1E005488B440810")),
		(9993248, Convert.FromHexString("85D278143B91A00700007D0C4863C2488B84C1A0030000C3")),
		(11917584, Convert.FromHexString("48895C24084889742410574883EC20488BF94883C128E825")),
		(11449808, Convert.FromHexString("4883EC28488B4108BA00000040488B8810650000E827C6EE")),
		(10015872, Convert.FromHexString("4885C9745648895C2408574883EC208BFA488BD985D27439")),
		(9978944, Convert.FromHexString("4885C97412488B81980100004885C074068378140A740233")),
		(9982176, Convert.FromHexString("4C6391280100004D85D27E1F4533C04883C1284C8B09498B")),
		(9836192, Convert.FromHexString("4053415641574883EC300FB781401500004C8BF24D63F848")),
		(11215280, Convert.FromHexString("488B05997A4105C3CCCCCCCCCCCCCCCC4885C90F84D70000")),
		(4663008, Convert.FromHexString("4883EC284C8B81180200004D85C074260FB681F8010000C0")),
		(13971968, Convert.FromHexString("48895C2420555733ED4C8D91A00000008BDD448BDD49392A")),
		(13973504, Convert.FromHexString("4883EC38488B4424684889442428488B4424604889442420")),
		(11789520, Convert.FromHexString("4881C118060000E954BE2100CCCCCCCCCCCCCCCCCCCCCCCC")),
		(9912656, Convert.FromHexString("4885C97422488B81980100004885C0741683781401751048")),
		(11217856, Convert.FromHexString("40535657415641574883EC20488B41084533FF4885C0498B")),
		(10208752, Convert.FromHexString("4C8BDC4881ECF8010000410F2973C8488B0542D2E3014833")),
		(13698256, Convert.FromHexString("405556488DAC2448FFFFFF4881ECB8010000488B055F93AE")),
		(13693200, Convert.FromHexString("48895C2418488954241055565741544155415641574883EC")),
		(11667376, Convert.FromHexString("4883EC284C8BC1BA120000004881C170010000E8C8C0AEFF")),
		(12782848, Convert.FromHexString("40534883EC50488B053B8BBC014833C44889442430F681B8")),
		(14689504, Convert.FromHexString("488BC448895818555657415641574883EC50F30F100D7A12")),
		(11769968, Convert.FromHexString("448B41484C8D49084533D2418BC24585C07E240F1F400066")),
		(13901792, Convert.FromHexString("4883EC28488B89107C00004885C9742748833A00740A488B12E8")),
		(10002480, Convert.FromHexString("48895C240848896C24104889742418574883EC20488D59088BEA")),
		(6644400, Convert.FromHexString("440FB781BA00000033C04C8B497066413BC07D120FB7C8493914")),
		(6296112, Convert.FromHexString("48895C24205556574883EC70410FB7E8488BDA488BF1E8F5F6FF")),
		(3727856, Convert.FromHexString("40534883EC20488BC1488D15202B6403")),
		(9449216, Convert.FromHexString("40534883EC50488B054B91B404488BD9")),
		(13650080, Convert.FromHexString("40534883EC20488B01488BD94885C074")),
		(11910304, Convert.FromHexString("488BC4488958084889681048897018574883EC6033EDC740")),
		(11910512, Convert.FromHexString("488BC44889580848897010574883EC60488BD948C740D000")),
		(11671760, Convert.FromHexString("40534883EC304C8BDA488BD94885D2750FC701FFFFFFFF48")),
		(12574240, Convert.FromHexString("48895C2410574881EC40040000488B0514BABF014833C448")),
		(11308576, Convert.FromHexString("48895C2418555657415641574883EC30F30F1041044C8D4C")),
		(12981088, Convert.FromHexString("40555641564157488DAC2428FFFFFF4881ECD8010000488B05CB84B9014833C4")),
		(12970672, Convert.FromHexString("488BC4555356574156488DA848FFFFFF4881EC900100000F2970C80F2978B844")),
		(12970208, Convert.FromHexString("48895C24084889742410574883EC50488BF9498BF04881C198010000488BDAE8")),
		(13001008, Convert.FromHexString("488BC4488958104889681848897020574881EC10010000F30F100D25D6500149")),
		(12963744, Convert.FromHexString("4C8BDC5355565741544881ECB0000000488B0591C8B9014833C4488984248000")),
		(12984672, Convert.FromHexString("48895C241848896C2420565741564881ECA0000000488B05CC76B9014833C448")),
		(10248736, Convert.FromHexString("4883EC28488B8910650000BA00020000E8DB1901004885C00F95C04883C428C3")),
		(10319408, Convert.FromHexString("0F1081202A0000488BC20F2902C3")),
		(6644464, Convert.FromHexString("48895C240833C0488BD9448BC84885D2744A440FB6124584")),
		(6298576, Convert.FromHexString("405356574881EC40010000488B05667C1F024833C4488984")),
		(6292944, Convert.FromHexString("48895C2408574883EC20F681BC00000004488BD94C8B8188")),
		(6358464, Convert.FromHexString("4883EC5833C041B801000000F0440FB18190000000741866")),
		(6305776, Convert.FromHexString("4C8BDC534881ECC0000000488B0546601F024833C4488944")),
		(5814368, Convert.FromHexString("488BC4488958185556574881ECF00000000F2970D80F2978")),
		(6644624, Convert.FromHexString("488B41604883C010C3")),
		(5869040, Convert.FromHexString("48895C24084889742410574883EC208BD98BFAB901000000410FB6F0E81F7FDF")),
		(3738928, Convert.FromHexString("654C8B0425580000004863C18B0D4EDE2406BA701100004C8D0CC50000000049")),
		(12948310, Convert.FromHexString("488B8060020000")),
		(12953577, Convert.FromHexString("E8C2420000")),
		(12971497, Convert.FromHexString("0F1061404C8BC70F5861300F281D85CD")),
		(12953582, Convert.FromHexString("F30F1047080FC6C0000F5945E00F1143")),
		(12939536, Convert.FromHexString("48895C241048896C24184889742420574883EC60488B81D8")),
		(12973424, Convert.FromHexString("488B81980200004533C90F57C0486388680200004883F904")),
		(12976160, Convert.FromHexString("405556574154415641574881EC98010000488B051098B901")),
		(14771456, Convert.FromHexString("488B442428488951404C8941484C8949600F28000F284810")),
		(4103824, Convert.FromHexString("E9DBA52200CCCCCCCCCCCCCCCCCCCCCCE9ABB52200CCCCCC")),
		(13923760, Convert.FromHexString("488BC4488958104889701855574156488DA898FEFFFF4881EC500200000F2970")),
		(13898992, Convert.FromHexString("4C8B82B0000000F30F5E5424304963C1F3410F100C804863442428F3410F1004")),
		(6350560, Convert.FromHexString("488BC448895818574881ECC00000000F2970E80F2978D8440F2940C8440F2948")),
		(6573360, Convert.FromHexString("48895C240848896C2410488974241848897C242041564883EC20418BE84C8BF2")),
		(6768528, Convert.FromHexString("48895C241848897C242055488BEC4883EC70488B059F5018024833C4488945F0")),
		(3921584, Convert.FromHexString("488B81980100004885C074053950147412488B89400100004885C90F85DFFFFF")),
		(15147936, Convert.FromHexString("40534883EC20418B4050488BD9F30F10058F7CF10089018B4270894104F30F10")),
		(15148176, Convert.FromHexString("48895C2408574883EC20488B4230488BDA488BF9488B5018F6421301742C6683")),
		(15148320, Convert.FromHexString("4883EC28488B4A48E803BE79FF80781011751A48B90000008002000000488548")),
		(14147600, Convert.FromHexString("488BC4488958205556574154415541564157488DA898FDFFFF4881EC30030000"))
	};

	public static HookCallSite[] ContinuousHookSites => new HookCallSite[3]
	{
		new HookCallSite(12672242u, 12675856u, Convert.FromHexString("E8190E0000"), NativeEventKind.AttackCandidate, IsCall: true),
		new HookCallSite(13652582u, 9449216u, Convert.FromHexString("E895DCBFFF"), NativeEventKind.CueBegin, IsCall: true),
		new HookCallSite(13664484u, 13650080u, Convert.FromHexString("E9B7C7FFFF"), NativeEventKind.CueEnd, IsCall: false)
	};

	public static ResolvedGameAddresses ResolveFile(string path, ulong moduleBase = 0uL)
	{
		return GameAddressResolver.ResolveFile(path, moduleBase);
	}

	public static ResolvedGameAddresses ResolveMemory(IGameMemoryReader memory, ulong moduleBase, uint moduleSizeHint, string buildLabel)
	{
		return GameAddressResolver.ResolveMemory(memory, moduleBase, moduleSizeHint, buildLabel);
	}

	public static bool IsCandidateProcessName(string processName)
	{
		if (!IsTrainerOrHelperName(processName))
		{
			return ContainsGameName(processName);
		}
		return false;
	}

	public static bool IsCandidateProcessName(string processName, int processId)
	{
		if (processId != Environment.ProcessId)
		{
			return IsCandidateProcessName(processName);
		}
		return false;
	}

	public static bool IsCandidateProcess(Process process)
	{
		ArgumentNullException.ThrowIfNull(process, "process");
		if (process.Id == Environment.ProcessId)
		{
			return false;
		}
		string processName;
		try
		{
			processName = process.ProcessName;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
		if (IsCandidateProcessName(processName))
		{
			return true;
		}
		long ticks;
		try
		{
			ticks = process.StartTime.ToUniversalTime().Ticks;
		}
		catch (Exception ex2) when (IsProcessMetadataException(ex2))
		{
			return false;
		}
		if (ProcessMetadataCache.TryGetValue(process.Id, out CachedProcessMetadata value) && value.BirthTicks == ticks)
		{
			return value.IsCandidate;
		}
		bool flag = false;
		try
		{
			ProcessModule mainModule = process.MainModule;
			if (mainModule != null)
			{
				FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(mainModule.FileName);
				flag = IsCandidateExecutable(processName, versionInfo.OriginalFilename, versionInfo.ProductName);
			}
		}
		catch (Exception ex3) when (IsProcessMetadataException(ex3))
		{
		}
		ProcessMetadataCache[process.Id] = new CachedProcessMetadata(ticks, flag);
		if (ProcessMetadataCache.Count > 4096)
		{
			ProcessMetadataCache.Clear();
		}
		return flag;
	}

	public static bool HasCachedMetadataCandidateProcess()
	{
		Process[] processes = Process.GetProcesses();
		HashSet<int> hashSet = new HashSet<int>();
		bool result = false;
		try
		{
			Process[] array = processes;
			foreach (Process process in array)
			{
				try
				{
					hashSet.Add(process.Id);
				}
				catch (InvalidOperationException)
				{
				}
			}
			array = processes;
			foreach (Process process2 in array)
			{
				try
				{
					if (IsCandidateProcess(process2))
					{
						result = true;
						break;
					}
				}
				catch (InvalidOperationException)
				{
				}
			}
		}
		finally
		{
			Process[] array = processes;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].Dispose();
			}
		}
		foreach (int key in ProcessMetadataCache.Keys)
		{
			if (!hashSet.Contains(key))
			{
				ProcessMetadataCache.TryRemove(key, out CachedProcessMetadata _);
			}
		}
		return result;
	}

	public static bool IsCandidateExecutable(string processName, string? originalFilename, string? productName)
	{
		if (!IsCandidateProcessName(processName) && (IsTrainerOrHelperName(processName) || !ContainsGameName(originalFilename ?? string.Empty)))
		{
			if (productName != null && productName.Contains("God of War", StringComparison.OrdinalIgnoreCase) && productName.Contains("Ragnar", StringComparison.OrdinalIgnoreCase))
			{
				return !IsTrainerOrHelperName(processName);
			}
			return false;
		}
		return true;
	}

	private static bool IsTrainerOrHelperName(string value)
	{
		if (!value.Equals("CottonTrainer", StringComparison.OrdinalIgnoreCase) && !value.StartsWith("CottonTrainer-", StringComparison.OrdinalIgnoreCase) && !value.StartsWith("CottonTrainer.", StringComparison.OrdinalIgnoreCase) && !value.Equals("CottonTrainerEngineProbe", StringComparison.OrdinalIgnoreCase))
		{
			return value.Equals("GoWrTestHost", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static bool IsProcessMetadataException(Exception ex)
	{
		if (ex is InvalidOperationException || ex is Win32Exception || ex is IOException || ex is UnauthorizedAccessException)
		{
			return true;
		}
		return false;
	}

	private static bool ContainsGameName(string value)
	{
		if (value.Contains("GoWR", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		string text = new string(value.Where(char.IsLetterOrDigit).ToArray());
		if (!text.Contains("GodOfWarRagnarok", StringComparison.OrdinalIgnoreCase))
		{
			return text.Contains("GodOfWarRagnarök", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static NativeDefenseBinding NativeDefenseBinding(ulong moduleBase, bool includeArrowSampler = false, bool includeShieldLeafObserver = false, bool includeHitSelectorHook = false)
	{
		return NativeDefenseBinding(moduleBase, null, null, includeArrowSampler, includeShieldLeafObserver, includeHitSelectorHook);
	}

	public static NativeDefenseBinding NativeDefenseBinding(ResolvedGameAddresses addresses, IGameMemoryReader memory, bool includeArrowSampler = false, bool includeShieldLeafObserver = false, bool includeHitSelectorHook = false)
	{
		return NativeDefenseBinding(addresses.ModuleBase, addresses, memory, includeArrowSampler, includeShieldLeafObserver, includeHitSelectorHook);
	}

	private static NativeDefenseBinding NativeDefenseBinding(ulong moduleBase, ResolvedGameAddresses? addresses, IGameMemoryReader? memory, bool includeArrowSampler, bool includeShieldLeafObserver, bool includeHitSelectorHook)
	{
		ulong moduleBase2 = moduleBase;
		ulong playerGlobal = A(96019504uL);
		ulong objectTable = A(60624160uL);
		ulong objectTableEnd = End();
		ulong handleTypeGlobal = A(100485128uL);
		NativeDefenseSite[] sites = ((addresses == null) ? NativeDefenseSites(moduleBase, includeArrowSampler, includeShieldLeafObserver) : NativeDefenseSites(addresses, memory ?? throw new ArgumentNullException("memory"), includeArrowSampler, includeShieldLeafObserver, includeHitSelectorHook));
		ulong inputSettingsGlobal = A(60555312uL);
		NativeDodgeBinding dodge = new NativeDodgeBinding(A(6350976uL), A(6358112uL), A(10306880uL), A(13550304uL), A(11552704uL), A(39273632uL), A(13287776uL), A(10266960uL), A(5258544uL), A(67262760uL), A(11784832uL), A(13551200uL), 0uL, 0uL);
		NativeRangedBinding ranged = new NativeRangedBinding(A(39262656uL), A(6173776uL), A(12939456uL), A(12942960uL));
		NativeForecastBinding forecast = new NativeForecastBinding(A(4102896uL), A(4103216uL), A(10267024uL), A(82309392uL), A(3829968uL), A(13118448uL), A(11910304uL), A(11910512uL), A(11671760uL), A(12574240uL), A(11308576uL), A(12981088uL), A(9554064uL), A(14065632uL));
		NativeConcussionBinding concussion = new NativeConcussionBinding(A(4103824uL), A(13923760uL), A(13898992uL), A(6350560uL), A(82309392uL), A(6173184uL), A(13907968uL), A(13917040uL));
		NativeContactBinding contact = new NativeContactBinding(A(4103856uL), A(13691408uL), A(3900160uL), A(6349616uL), A(3902160uL), A(3902512uL), A(14260848uL), A(11769248uL), A(13118848uL));
		NativeWaveTargetBinding waveTarget = new NativeWaveTargetBinding(A(11783744uL), A(10243888uL), A(11911600uL), A(12830256uL), A(11911696uL));
		ulong resolveGameObject = A(6173632uL);
		ulong factionHostile = A(11911376uL);
		ulong beamFilterInit = A(3890384uL);
		ulong beamQuery = A(4103200uL);
		ulong beamFilter = A(13946400uL);
		ulong beamInit = A(13929344uL);
		ulong beamPose = A(13933152uL);
		ulong beamIgnoredObject = A(11804192uL);
		ulong beamEmitterTransform = A(6237696uL);
		ulong beamFindArrow = A(10191616uL);
		ulong beamChaseInit = AOptional(13929440uL);
		ulong beamChaseScriptInit = AOptional(13953872uL);
		ulong beamChaseScriptUpdate = AOptional(13954288uL);
		ulong beamChasePlayerScriptInit = AOptional(13953904uL);
		ulong beamChasePlayerScriptUpdate = AOptional(13954448uL);
		ulong beamContactResolve = ((addresses == null) ? 0 : AOptional(13951728uL));
		return new NativeDefenseBinding(moduleBase2, playerGlobal, objectTable, objectTableEnd, handleTypeGlobal, sites, null, inputSettingsGlobal, dodge, ranged, forecast, concussion, PreviewMeleeEvadeDirection: true, TraceNativeExecution: true, contact, waveTarget, new NativeSpatialBinding(resolveGameObject, factionHostile, beamFilterInit, beamQuery, beamFilter, beamInit, beamPose, beamIgnoredObject, beamEmitterTransform, beamFindArrow, beamChaseInit, beamChaseScriptInit, beamChaseScriptUpdate, beamChasePlayerScriptInit, beamChasePlayerScriptUpdate, beamContactResolve), A(11785504uL), new NativeBranchBinding(A(11743792uL), A(11743904uL), A(11744480uL)), new NativeQueuedWaveBinding(A(13928560uL), A(13928528uL), A(13928496uL), A(13927776uL), A(58195904uL)), new NativeBlueBinding(A(3727856uL), A(88391768uL), A(13550624uL)), new NativeLateResponseBinding(A(11740912uL), A(11765392uL), A(11773568uL), A(11776480uL), A(88392922uL)), new NativeDisplacementBinding(A(11580160uL), A(11580464uL)), A(11785456uL), A(13930224uL), new NativeProtectionStartBinding(A(9553200uL), A(13389328uL)), new NativeAuthoredSourceBinding(A(13131568uL), A(13121536uL), A(14256832uL), A(11795120uL)), new NativeWaveRequestBinding(A(13901792uL), A(10002480uL), A(6644400uL), A(6296112uL)), new NativeDynamicPhysicalBinding(A(13693200uL), A(11667376uL), A(12782848uL), A(14689504uL), A(11769968uL)), A(13698256uL), A(10208752uL), new NativeLivePhysicalBinding(A(60623640uL), A(10216608uL), A(6343888uL), A(9984480uL), A(10005760uL), A(9993248uL), A(11917584uL), A(10266960uL), A(11449808uL)), new NativeExplicitPhysicalBinding(A(11215280uL), A(4663008uL), A(13971968uL), A(13973504uL), A(11789520uL), A(9912656uL), A(11217856uL)), new NativeContactCallbacksBinding(A(10015872uL), A(9978944uL), A(9982176uL), A(9836192uL)), A(6234800uL), new NativeTimedWaveBinding(A(3738832uL), A(4095248uL), A(5837072uL), A(31049600uL), A(39039556uL), A(15015712uL), A(100485208uL), A(100485192uL), A(31638768uL), A(6173328uL), A(13897056uL)), new NativeCurrentClockBinding(A(8557568uL), A(10484144uL), A(58195896uL), A(6673904uL), A(4068816uL), A(6659792uL), A(60869973uL), A(5805904uL)))with
		{
			IncludeArrowSampler = includeArrowSampler,
			IncludeShieldLeafObserver = includeShieldLeafObserver,
			IncludeHitSelectorHook = includeHitSelectorHook,
			GameAddresses = addresses,
			AllowLegacyAddressMap = (addresses == null)
		};
		ulong A(ulong referenceRva)
		{
			checked
			{
				if (addresses != null)
				{
					return addresses.ResolveAddress((uint)referenceRva);
				}
				return moduleBase + referenceRva;
			}
		}
		ulong AOptional(ulong referenceRva)
		{
			checked
			{
				if (addresses != null)
				{
					if (!addresses.TryGet((uint)referenceRva, out ResolvedAddress address))
					{
						return 0uL;
					}
					return address.Address;
				}
				return moduleBase + referenceRva;
			}
		}
		ulong End()
		{
			checked
			{
				if (addresses != null)
				{
					return addresses.ModuleBase + addresses.ModuleSize;
				}
				return moduleBase + 110977024;
			}
		}
	}

	public static NativeDefenseSite[] NativeDefenseSites(ulong moduleBase, bool includeArrowSampler = false, bool includeShieldLeafObserver = false)
	{
		return new NativeDefenseSite[54]
		{
			new NativeDefenseSite(moduleBase + 3594673, moduleBase + 10190544, Convert.FromHexString("E81AA56400"), NativeDefenseSiteKind.Frame),
			new NativeDefenseSite(moduleBase + 10218182, moduleBase + 10208048, Convert.FromHexString("E865D8FFFF"), NativeDefenseSiteKind.Window),
			new NativeDefenseSite(moduleBase + 7394747, moduleBase + 7397664, Convert.FromHexString("E8600B0000"), NativeDefenseSiteKind.Input),
			new NativeDefenseSite(moduleBase + 11735925, 0uL, Convert.FromHexString("FF9080000000"), NativeDefenseSiteKind.Bind),
			new NativeDefenseSite(moduleBase + 13732758, moduleBase + 13736704, Convert.FromHexString("E8650F0000"), NativeDefenseSiteKind.Result),
			new NativeDefenseSite(moduleBase + 13384189, moduleBase + 11002608, Convert.FromHexString("E8EEA8DBFF"), NativeDefenseSiteKind.Report),
			new NativeDefenseSite(moduleBase + 13695724, moduleBase + 10267456, Convert.FromHexString("E84FB0CBFF"), NativeDefenseSiteKind.Protection),
			new NativeDefenseSite(moduleBase + 10588761, moduleBase + 11566544, Convert.FromHexString("E872EB0E00"), NativeDefenseSiteKind.InputUpdate),
			new NativeDefenseSite(moduleBase + 3866173, moduleBase + 3853408, Convert.FromHexString("E81ECEFFFF"), NativeDefenseSiteKind.StickLeft),
			new NativeDefenseSite(moduleBase + 3866254, moduleBase + 3853408, Convert.FromHexString("E8CDCDFFFF"), NativeDefenseSiteKind.StickRight),
			new NativeDefenseSite(moduleBase + 13695544, moduleBase + 10279584, Convert.FromHexString("E863E0CBFF"), NativeDefenseSiteKind.Evade),
			new NativeDefenseSite(moduleBase + 10379298, moduleBase + 10402400, Convert.FromHexString("E8395A0000"), NativeDefenseSiteKind.MotionUpdate),
			new NativeDefenseSite(moduleBase + 14258652, moduleBase + 14685472, Convert.FromHexString("E83F830600"), NativeDefenseSiteKind.ActionUpdate),
			new NativeDefenseSite(moduleBase + 10218092, moduleBase + 13118752, Convert.FromHexString("E8AF422C00"), NativeDefenseSiteKind.CollisionTiming),
			new NativeDefenseSite(moduleBase + 11761252, moduleBase + 11758192, Convert.FromHexString("E807F4FFFF"), NativeDefenseSiteKind.CandidateGate),
			new NativeDefenseSite(moduleBase + 10198529, moduleBase + 10217600, Convert.FromHexString("E87A4A0000"), NativeDefenseSiteKind.PrepareThreats),
			new NativeDefenseSite(moduleBase + 10404447, moduleBase + 12759168, Convert.FromHexString("E81CEE2300"), NativeDefenseSiteKind.MotionCommit),
			new NativeDefenseSite(moduleBase + 10404014, moduleBase + 14060192, Convert.FromHexString("E8EDC93700"), NativeDefenseSiteKind.MotionProduce),
			new NativeDefenseSite(moduleBase + 10404114, moduleBase + 14061952, Convert.FromHexString("E869D03700"), NativeDefenseSiteKind.MotionResolve),
			new NativeDefenseSite(moduleBase + 11741103, moduleBase + 11739504, Convert.FromHexString("E8BCF9FFFF"), NativeDefenseSiteKind.EvadeIntentContext),
			new NativeDefenseSite(moduleBase + 14130050, moduleBase + 14147600, Convert.FromHexString("E889440000"), NativeDefenseSiteKind.EscapeController),
			new NativeDefenseSite(moduleBase + 11745168, moduleBase + 11745168, Convert.FromHexString("48895C2408"), NativeDefenseSiteKind.TracePrefilter, EntryPoint: true),
			new NativeDefenseSite(moduleBase + 11570704, moduleBase + 11570704, Convert.FromHexString("0FB68150110000"), NativeDefenseSiteKind.TraceBinding, EntryPoint: true),
			new NativeDefenseSite(moduleBase + 9554064, moduleBase + 9554064, Convert.FromHexString("40534883EC60"), NativeDefenseSiteKind.TraceClock, EntryPoint: true),
			new NativeDefenseSite(moduleBase + 14258904, moduleBase + 11734352, Convert.FromHexString("E8737AD9FF"), NativeDefenseSiteKind.GlobalInput),
			new NativeDefenseSite(moduleBase + 12983463, moduleBase + 10279584, Convert.FromHexString("E8F4BDD6FF"), NativeDefenseSiteKind.EvadeArrow),
			new NativeDefenseSite(moduleBase + 13947476, moduleBase + 10279584, Convert.FromHexString("E84708C8FF"), NativeDefenseSiteKind.EvadeBeam),
			new NativeDefenseSite(moduleBase + 13903699, moduleBase + 10279584, Convert.FromHexString("E848B3C8FF"), NativeDefenseSiteKind.EvadeConcussion),
			new NativeDefenseSite(moduleBase + 13733895, moduleBase + 13729600, Convert.FromHexString("E834EFFFFF"), NativeDefenseSiteKind.ParryReaction),
			new NativeDefenseSite(moduleBase + 10191223, moduleBase + 10195152, Convert.FromHexString("E8540F0000"), NativeDefenseSiteKind.ContactPass),
			new NativeDefenseSite(moduleBase + 11738043, moduleBase + 14684304, Convert.FromHexString("E8D0F42C00"), NativeDefenseSiteKind.DefenseCommit),
			new NativeDefenseSite(moduleBase + 11776480, moduleBase + 11776480, Convert.FromHexString("488BC448895810"), NativeDefenseSiteKind.Transition, EntryPoint: true),
			new NativeDefenseSite(moduleBase + 9554336, moduleBase + 9554336, Convert.FromHexString("48895C2408"), NativeDefenseSiteKind.ScriptStop, EntryPoint: true),
			new NativeDefenseSite(moduleBase + 11736966, moduleBase + 11760592, Convert.FromHexString("E8455C0000"), NativeDefenseSiteKind.DefenseCollect),
			new NativeDefenseSite(moduleBase + 11761141, moduleBase + 11760592, Convert.FromHexString("E8D6FDFFFF"), NativeDefenseSiteKind.DefenseCollect),
			new NativeDefenseSite(moduleBase + 11736727, moduleBase + 13118752, Convert.FromHexString("E884161500"), NativeDefenseSiteKind.DefenseWindow),
			new NativeDefenseSite(moduleBase + 11760863, moduleBase + 13118752, Convert.FromHexString("E83CB81400"), NativeDefenseSiteKind.DefenseWindow),
			new NativeDefenseSite(moduleBase + 11761796, moduleBase + 13118752, Convert.FromHexString("E897B41400"), NativeDefenseSiteKind.DefenseWindow),
			new NativeDefenseSite(moduleBase + 11746218, moduleBase + 13118752, Convert.FromHexString("E871F11400"), NativeDefenseSiteKind.DefenseWindow),
			new NativeDefenseSite(moduleBase + 11746367, moduleBase + 11760592, Convert.FromHexString("E88C370000"), NativeDefenseSiteKind.DefenseCollect),
			new NativeDefenseSite(moduleBase + 11761840, moduleBase + 11760592, Convert.FromHexString("E81BFBFFFF"), NativeDefenseSiteKind.DefenseCollect),
			new NativeDefenseSite(moduleBase + 11762379, moduleBase + 13118752, Convert.FromHexString("E850B21400"), NativeDefenseSiteKind.DefenseWindow),
			new NativeDefenseSite(moduleBase + 11762519, moduleBase + 11760592, Convert.FromHexString("E874F8FFFF"), NativeDefenseSiteKind.DefenseCollect),
			new NativeDefenseSite(moduleBase + 11764075, moduleBase + 13118752, Convert.FromHexString("E8B0AB1400"), NativeDefenseSiteKind.DefenseWindow),
			new NativeDefenseSite(moduleBase + 11764301, moduleBase + 11760592, Convert.FromHexString("E87EF1FFFF"), NativeDefenseSiteKind.DefenseCollect),
			new NativeDefenseSite(moduleBase + 11766262, moduleBase + 13118752, Convert.FromHexString("E825A31400"), NativeDefenseSiteKind.DefenseWindow),
			new NativeDefenseSite(moduleBase + 11766306, moduleBase + 11760592, Convert.FromHexString("E8A9E9FFFF"), NativeDefenseSiteKind.DefenseCollect),
			new NativeDefenseSite(moduleBase + 11766738, moduleBase + 13118752, Convert.FromHexString("E849A11400"), NativeDefenseSiteKind.DefenseWindow),
			new NativeDefenseSite(moduleBase + 11766783, moduleBase + 11760592, Convert.FromHexString("E8CCE7FFFF"), NativeDefenseSiteKind.DefenseCollect),
			new NativeDefenseSite(moduleBase + 10198036, moduleBase + 13914576, Convert.FromHexString("E8B7B53800"), NativeDefenseSiteKind.WaveBirth),
			new NativeDefenseSite(moduleBase + 15013923, moduleBase + 10192480, Convert.FromHexString("E8386EB6FF"), NativeDefenseSiteKind.TimedWaveEnqueue),
			new NativeDefenseSite(moduleBase + 10192480, moduleBase + 10192480, Convert.FromHexString("83B95012000018"), NativeDefenseSiteKind.WaveAppend, EntryPoint: true),
			new NativeDefenseSite(moduleBase + 13652582, moduleBase + 9449216, Convert.FromHexString("E895DCBFFF"), NativeDefenseSiteKind.BlueCueBegin),
			new NativeDefenseSite(moduleBase + 13664484, moduleBase + 13650080, Convert.FromHexString("E9B7C7FFFF"), NativeDefenseSiteKind.BlueCueEnd, EntryPoint: false, TailJump: true)
		}.Concat((!includeArrowSampler) ? ((IEnumerable<NativeDefenseSite>)Array.Empty<NativeDefenseSite>()) : ((IEnumerable<NativeDefenseSite>)new NativeDefenseSite[5]
		{
			new NativeDefenseSite(moduleBase + 12986776, moduleBase + 12987968, Convert.FromHexString("E8A3040000"), NativeDefenseSiteKind.ArrowContact),
			new NativeDefenseSite(moduleBase + 12987209, moduleBase + 12987968, Convert.FromHexString("E8F2020000"), NativeDefenseSiteKind.ArrowContact),
			new NativeDefenseSite(moduleBase + 12987497, moduleBase + 12987968, Convert.FromHexString("E8D2010000"), NativeDefenseSiteKind.ArrowContact),
			new NativeDefenseSite(moduleBase + 12989541, moduleBase + 13714704, Convert.FromHexString("E8A6100B00"), NativeDefenseSiteKind.ArrowPredict),
			new NativeDefenseSite(moduleBase + 13716322, moduleBase + 13732672, Convert.FromHexString("E8D93F0000"), NativeDefenseSiteKind.ArrowConsume)
		})).Concat((!includeShieldLeafObserver) ? ((IEnumerable<NativeDefenseSite>)Array.Empty<NativeDefenseSite>()) : ((IEnumerable<NativeDefenseSite>)new NativeDefenseSite[1]
		{
			new NativeDefenseSite(moduleBase + 11776865, moduleBase + 11778528, Convert.FromHexString("E87A060000"), NativeDefenseSiteKind.ShieldLeaf)
		})).ToArray();
	}

	public static NativeDefenseSite[] NativeDefenseSites(ResolvedGameAddresses addresses, IGameMemoryReader memory, bool includeArrowSampler = false, bool includeShieldLeafObserver = false, bool includeHitSelectorHook = false)
	{
		ArgumentNullException.ThrowIfNull(addresses, "addresses");
		ArgumentNullException.ThrowIfNull(memory, "memory");
		List<NativeDefenseSite> list = NativeDefenseSites(0uL, includeArrowSampler, includeShieldLeafObserver).Select(delegate(NativeDefenseSite site)
		{
			uint num;
			uint? targetReferenceRva;
			ulong address;
			checked
			{
				num = (uint)site.Address;
				targetReferenceRva = ((site.Target == 0L) ? ((uint?)null) : new uint?((uint)site.Target));
				address = addresses.ResolveAddress(num);
			}
			long num2;
			if (targetReferenceRva.HasValue)
			{
				uint valueOrDefault = targetReferenceRva.GetValueOrDefault();
				num2 = (long)addresses.ResolveAddress(valueOrDefault);
			}
			else
			{
				num2 = 0L;
			}
			ulong target = (ulong)num2;
			byte[] array = new byte[site.Original.Length];
			if (!memory.TryRead(address, array))
			{
				throw new InvalidDataException($"无法读取已解析的 Hook 指令：{site.Kind} RVA 0x{addresses.ResolveRva(num):X}");
			}
			return site with
			{
				Address = address,
				Target = target,
				Original = array,
				SiteReferenceRva = num,
				TargetReferenceRva = targetReferenceRva
			};
		}).ToList();
		if (includeHitSelectorHook)
		{
			NativeDefenseSite nativeDefenseSite = TryCreateHitSelectorSite(addresses, memory);
			if ((object)nativeDefenseSite != null)
			{
				list.Add(nativeDefenseSite);
			}
		}
		return list.ToArray();
	}

	private static NativeDefenseSite? TryCreateHitSelectorSite(ResolvedGameAddresses addresses, IGameMemoryReader memory)
	{
		byte[] array = Convert.FromHexString("4883EC38488B4424684889442428488B4424604889442420");
		byte[] array2 = Convert.FromHexString("48895C241048896C24184889742420");
		if (!addresses.TryGet(13973504u, out ResolvedAddress address) || address.Address == 0L || address.Address < addresses.ModuleBase || address.CurrentRva >= addresses.ModuleSize)
		{
			return null;
		}
		byte[] array3 = new byte[array.Length];
		if (!memory.TryRead(address.Address, array3) || !((ReadOnlySpan<byte>)array3.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array))
		{
			return null;
		}
		checked
		{
			ulong num = address.Address + (ulong)array.Length;
			byte[] array4 = new byte[5];
			if (!memory.TryRead(num, array4) || array4[0] != 232)
			{
				return null;
			}
			int num2 = BinaryPrimitives.ReadInt32LittleEndian(array4.AsSpan(1));
			long num3 = (long)num + 5 + num2;
			if (num3 < 0)
			{
				return null;
			}
			ulong num4 = (ulong)num3;
			ulong num5 = addresses.ModuleBase + addresses.ModuleSize;
			if (num4 < addresses.ModuleBase || num4 >= num5)
			{
				return null;
			}
			byte[] array5 = new byte[array2.Length];
			if (!memory.TryRead(num4, array5) || !((ReadOnlySpan<byte>)array5.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)array2))
			{
				return null;
			}
			return new NativeDefenseSite(num, num4, array4, NativeDefenseSiteKind.HitSelector, EntryPoint: false, TailJump: false, 13973504u);
		}
	}

	public static void ValidateFile(string path)
	{
		ResolveFile(path, 0uL);
	}

	public static void ValidateMemory(IGameMemoryReader memory, ResolvedGameAddresses addresses)
	{
		addresses.ValidateMemory(memory);
	}

	public static void ValidateMemory(IGameMemoryReader memory, ulong moduleBase)
	{
		if (moduleBase < 65536 || moduleBase > 140737377312767L)
		{
			throw new InvalidDataException("游戏模块基址无效");
		}
		Span<byte> span = stackalloc byte[5];
		HookCallSite[] continuousHookSites = ContinuousHookSites;
		foreach (HookCallSite hookCallSite in continuousHookSites)
		{
			if (!memory.TryRead(moduleBase + hookCallSite.SiteRva, span) || !((ReadOnlySpan<byte>)span).SequenceEqual((ReadOnlySpan<byte>)hookCallSite.ExpectedBytes))
			{
				throw new InvalidDataException("旧版或其他修改器仍占有防御调用点，请先停止旧连接再连接原生A候选");
			}
		}
		Span<byte> span2 = stackalloc byte[Anchors.Max(((int Rva, byte[] Bytes) anchor) => anchor.Bytes.Length)];
		(int, byte[])[] anchors = Anchors;
		for (int i = 0; i < anchors.Length; i++)
		{
			(int, byte[]) tuple = anchors[i];
			Span<byte> span3 = span2.Slice(0, tuple.Item2.Length);
			if (!memory.TryRead(moduleBase + (ulong)tuple.Item1, span3) || !((ReadOnlySpan<byte>)span3).SequenceEqual((ReadOnlySpan<byte>)tuple.Item2))
			{
				throw new InvalidDataException($"运行中的游戏特征不匹配：RVA 0x{tuple.Item1:X}；暂不连接");
			}
		}
	}
}
