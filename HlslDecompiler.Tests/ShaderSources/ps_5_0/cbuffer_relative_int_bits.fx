cbuffer C : register(b0)
{
	float4 f[8];
	int4 n[8];
	uint k;
};

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	nointerpolation uint idx : IDX;
};

float4 main(PS_IN i) : SV_Target
{
	int t0 = i.idx + k & 7;
	return (float)(n[t0].x) * f[t0] + asfloat(n[t0 ^ 1]) + (float)(n[t0].y);
}
