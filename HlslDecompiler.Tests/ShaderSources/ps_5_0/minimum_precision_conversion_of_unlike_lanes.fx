uint4 g;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	min16float scale : SCALE;
};

float4 main(PS_IN i) : SV_Target
{
	uint t0 = (uint)i.texcoord.x ^ g.x;
	return float4((min16float2)uint2(t0 & 1, t0 >> 1) * i.scale.xx, 0, 1);
}
