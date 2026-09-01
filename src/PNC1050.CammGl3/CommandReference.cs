namespace PNC1050.CammGl3;

/// <summary>
/// Authoritative CAMM-GL III Mode 2 command references from:
/// Roland DG Corporation — Model PNC-1050 User's Manual, Chapter 4.1
/// "List of CAMM-GL III Instructions" (mode 2).
/// Do not invent commands beyond this documented set.
/// </summary>
public static class CommandReference
{
    public const string SourceDocument =
        "Roland PNC-1050 User's Manual, Chapter 4.1 List of CAMM-GL III Instructions (mode 2)";

    // Each entry: mnemonic -> (format, meaning, manual explanation)
    public static readonly IReadOnlyDictionary<string, CommandDoc> Mode2 = new Dictionary<string, CommandDoc>
    {
        ["IN"] = new("IN;", "None", "Initialize"),
        ["PA"] = new("PA x1,y1...,xn,yn; | PA;", "Absolute XY coordinates", "Plot Absolute"),
        ["PR"] = new("PR Δx1,Δy1...,Δxn,Δyn;", "Relative XY coordinates", "Plot Relative"),
        ["PU"] = new("PU x1,y1...,xn,yn; | PU;", "XY coordinates optional", "Tool Up"),
        ["PD"] = new("PD x1,y1...,xn,yn; | PD;", "XY coordinates optional", "Tool Down"),
        ["SP"] = new("SP n; | SP;", "Pen number", "Select Pen (common HP-GL; pen change handled per panel P-CHANGE)"),
        ["AA"] = new("AA x,y,Øc(,Ød);", "Arc Absolute", "Arc Absolute"),
        ["AR"] = new("AR Δx,Δy,Øc(,Ød);", "Arc Relative", "Arc Relative"),
        ["CI"] = new("CI r(,Ød);", "Radius", "Circle"),
        ["VS"] = new("VS v; | VS;", "Tool speed cm/sec [1—20]", "Velocity Select"),
        ["SC"] = new("SC Xmin,Xmax,Ymin,Ymax; | SC;", "User scaling", "Scaling"),
        ["IP"] = new("IP P1x,P1y,P2x,P2y; | IP;", "P1 & P2", "Input P1 & P2"),
        ["IW"] = new("IW LLx,LLy,URx,URy; | IW;", "Window", "Input Window"),
        ["DF"] = new("DF;", "None", "Default"),
        ["OA"] = new("OA;", "None", "Output Actual Point"),
        ["OH"] = new("OH;", "None", "Output Hard-Clip Limits"),
        ["OI"] = new("OI;", "None", "Output Identification"),
        ["OS"] = new("OS;", "None", "Output Status"),
        ["OE"] = new("OE;", "None", "Output Error"),
        ["!PG"] = new("!PG n;", "Page feed mm [-1600—+1600]", "Page Feed (mode1/mode2 common)"),
        ["!ST"] = new("!ST n;", "Select tool [0,1]", "Select Tool"),
        ["!NR"] = new("!NR;", "None", "Not Ready"),
    };

    /// <summary>
    /// Device control instructions (ESC . x) from Chapter 4.2 — used for RS-232 handshake/buffer.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, CommandDoc> DeviceControl = new Dictionary<string, CommandDoc>
    {
        ["ESC.B"] = new("ESC.B", "None", "Output Remaining Buffer Capacity"),
        ["ESC.O"] = new("ESC.O", "None", "Output Status of Buffer/Pause"),
        ["ESC.E"] = new("ESC.E", "None", "Output RS-232C Error Code"),
        ["ESC.L"] = new("ESC.L", "None", "Output I/O Buffer Size"),
        ["ESC.K"] = new("ESC.K", "None", "Abort CAMM-GL III Instruction / clear buffer"),
        ["ESC.J"] = new("ESC.J", "None", "Abort Device Control Instruction"),
        ["ESC.R"] = new("ESC.R", "None", "Initialize Device Control Instruction"),
        ["ESC.@"] = new("ESC.@ P1;P2:", "DTR control", "Controls DTR / hardware handshake"),
    };
}

public readonly record struct CommandDoc(string Format, string Parameters, string Explanation);
