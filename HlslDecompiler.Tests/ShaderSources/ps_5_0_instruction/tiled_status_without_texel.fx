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
	float4 o;

	int r0;
	{
		uint tiledStatus;
		float4 tiledTexel;
		tiledTexel = tex.Sample(samp, i.texcoord.xy, int2(0, 0), 0.5, tiledStatus);
		r0 = tiledStatus;
	}
	r0 = CheckAccessFullyMapped((uint)r0.x) ? -1 : 0;
	o.x = (r0.x != 0) ? 1 : 0;
	{
		uint tiledStatus;
		Element tiledElement = elements.Load(i.index, tiledStatus);
		r0 = tiledStatus;
	}
	r0 = CheckAccessFullyMapped((uint)r0.x) ? -1 : 0;
	o.y = (float)(uint)r0.x;
	o.zw = float2(0, 1);

	return o;
}
