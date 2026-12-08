Buffer<float4> b;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	min16float scale : SCALE;
};

float4 main(PS_IN i) : SV_Target
{
	return float4((min16float2)(asint(b.Load((uint)i.texcoord.x).xy)) * i.scale.xx, 0, 1);
}
