cbuffer C : register(b0)
{
	float alphaRef;
	float2 texel;
};

SamplerState s;
Texture2D t;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = t.Sample(s, i.texcoord);
	clip(t0.w * i.color.w - alphaRef);
	float t1 = t.Sample(s, i.texcoord.xy + float2(-1, 0) * texel.xy).w;
	float t2 = t.Sample(s, i.texcoord.xy + float2(0, -1) * texel.xy).w;
	float t3 = t.Sample(s, i.texcoord.xy + float2(0, 1) * texel.xy).w;
	float t4 = t.Sample(s, i.texcoord.xy + float2(1, 0) * texel.xy).w;
	float t5 = 1 - min(abs(t1 - i.color.w * t0.w) + abs(t4 - i.color.w * t0.w) + abs(t3 - i.color.w * t0.w) + abs(t2 - i.color.w * t0.w), 1);
	float4 t6 = t0 * i.color;
	return float4(t5 * t6.xyz, t6.w);
}
