struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint idx : IDX;
};

uint4 main(PS_IN i) : SV_Target
{
	return uint4(i.idx == 2 ? 1075838976 : asint(i.texcoord.x), i.idx > 4 ? 1065353216 : asint(i.texcoord.z), asuint(i.texcoord.z), asuint(i.texcoord.w));
}
