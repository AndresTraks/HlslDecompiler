cbuffer cb : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0 = tex.Sample(s, texcoord.xy);
	r1 = texel.xyxy * float4(1, 0, 2, 0) + texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r0 = max(r0, r2);
	r0 = max(r1, r0);
	r1 = texel.xyxy * float4(3, 0, 4, 0) + texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r0 = max(r0, r2);
	o = max(r1, r0);

	return o;
}
