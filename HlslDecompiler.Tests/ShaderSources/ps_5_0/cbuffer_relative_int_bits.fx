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
	uint t0 = (i.idx + k) & 7;
	float2 t1 = (float2)(n[t0].xy);
	return t1.x * f[t0] + asfloat(n[t0 ^ 1]) + t1.y;
}
