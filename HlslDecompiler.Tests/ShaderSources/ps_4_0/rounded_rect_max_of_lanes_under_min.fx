cbuffer C : register(b0)
{
	float4 rect;
	float4 color;
	float border;
	float radius;
};

SamplerState s;
Texture2D tex;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t0 = -0.5 * rect.zw + abs(i.texcoord - rect.xy - 0.5 * rect.zw) + radius;
	float t1 = length(max(t0, 0)) + min(max(t0.x, t0.y), 0) - radius;
	float t2 = saturate(0.5 * border - abs(0.5 * border + t1) + 0.5);
	float4 t3 = tex.Sample(s, i.texcoord1);
	return float4(lerp(t3.xyz * color.xyz, 1, t2), t3.w * color.w * saturate(0.5 - t1));
}
