struct Element
{
	float a;
	int b;
};

SamplerState samp;
Texture2D tex;
StructuredBuffer<Element> elements : register(t1);

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	nointerpolation uint index : INDEX;
};

float4 main(PS_IN i) : SV_Target
{
	uint t2;
	float t0 = elements.Load(i.index, t2).a;
	uint t3;
	float t1 = tex.Sample(samp, i.texcoord, int2(0, 0), 0.5, t3).x;
	return float4(CheckAccessFullyMapped(t3) ? 1.0 : 0.0, (float)t2, 0, 1);
}
