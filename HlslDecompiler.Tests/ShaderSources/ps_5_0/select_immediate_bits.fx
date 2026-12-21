struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint idx : IDX;
};

float4 main(PS_IN i) : SV_Target
{
	uint t0 = i.idx == 3 ? 1088421888 : asuint(i.texcoord.y);
	return float4(asfloat(t0), (float)(t0 >> 30), asfloat(t0 ^ -2147483648), 1);
}
