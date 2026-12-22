cbuffer C : register(b0)
{
	float2 texel;
	float4 tint;
};

SamplerState s;
Texture2D tex;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0 = tex.Sample(s, i.texcoord.xy);
	r0 = r0 + tint;
	r1 = texel.xyxy * float4(1, 0, 0, 1) + i.texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r0 = r0 + r2;
	r0 = r1 + r0;
	r1.xy = i.texcoord.xy + texel.xy;
	r1 = tex.Sample(s, r1.xy);
	r0 = r0 + r1;
	r1 = texel.xyxy * float4(0, 2, 1, 2) + i.texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r0 = r0 + r2;
	o = r1 + r0;

	return o;
}
