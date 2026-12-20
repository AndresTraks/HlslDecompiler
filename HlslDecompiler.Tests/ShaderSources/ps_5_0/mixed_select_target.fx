struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint sv_isfrontface : SV_IsFrontFace;
	nointerpolation uint sv_sampleindex : SV_SampleIndex;
};

uint2 main(PS_IN i) : SV_Target
{
	return i.sv_isfrontface ? uint2(asuint(i.texcoord.x), i.sv_sampleindex) : uint2(i.sv_sampleindex, (uint)asint(i.texcoord.y) >> 1);
}
