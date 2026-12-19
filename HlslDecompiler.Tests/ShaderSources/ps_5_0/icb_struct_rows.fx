struct IcbRow
{
	float m0;
	int m1;
	int m2;
	float m3;
};

static const IcbRow icb[3] =
{
	{ 0.5, 3, -1, 2 },
	{ 0.25, 12, 1, 4 },
	{ 0.125, 48, -2, 8 },
};

struct PS_IN
{
	nointerpolation uint idx : IDX;
	float4 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	uint t0 = i.idx % 3;
	return float4(i.texcoord.x * icb[t0].m0, (float)(i.idx & icb[t0].m1), (float)(icb[t0].m2), i.texcoord.y + icb[t0].m3);
}
