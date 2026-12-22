cbuffer C : register(b0)
{
	int mode;
	float4 tint;
	float threshold;
};

SamplerState s;
Texture2D tex;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = tex.Sample(s, i.texcoord);
	float4 t1 = t0 * i.color;
	switch (mode) {
		case 0:
			return t1;
		case 1:
			return float4(dot(t1.xyz, float3(0.298999995, 0.587000012, 0.114000000)).xxx, t1.w);
		case 2:
			return t1 * tint;
		case 3:
			clip(t1.w - threshold);
			return t1;
		default:
			return float4(1 - t1.xyz, t1.w);
	}
}
