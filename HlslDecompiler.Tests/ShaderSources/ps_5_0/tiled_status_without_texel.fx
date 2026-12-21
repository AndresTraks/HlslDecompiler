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
	uint t0;
	float t1 = elements.Load(i.index, t0).a;
	uint t2;
	float t3 = tex.Sample(samp, i.texcoord, int2(0, 0), 0.5, t2).x;
	return float4(CheckAccessFullyMapped(t2) ? 1.0 : 0, (float)t0, 0, 1);
}
