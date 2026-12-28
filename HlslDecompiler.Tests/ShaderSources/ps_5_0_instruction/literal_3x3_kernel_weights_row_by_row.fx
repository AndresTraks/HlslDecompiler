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
	r0.xy = texcoord.xy + -(texel.xy);
	r0 = tex.Sample(s, r0.xy);
	r1 = texel.xyxy * float4(0, -1, 1, -1) + texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r2 = r2 * float4(0.125, 0.125, 0.125, 0.125);
	r0 = r0 * float4(0.0625, 0.0625, 0.0625, 0.0625) + r2;
	r0 = r1 * float4(0.0625, 0.0625, 0.0625, 0.0625) + r0;
	r1 = texel.xyxy * float4(-1, 0, 1, 0) + texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r0 = r2 * float4(0.125, 0.125, 0.125, 0.125) + r0;
	r2 = tex.Sample(s, texcoord.xy);
	r0 = r2 * float4(0.25, 0.25, 0.25, 0.25) + r0;
	r0 = r1 * float4(0.125, 0.125, 0.125, 0.125) + r0;
	r1 = texel.xyxy * float4(-1, 1, 0, 1) + texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r0 = r2 * float4(0.0625, 0.0625, 0.0625, 0.0625) + r0;
	r0 = r1 * float4(0.125, 0.125, 0.125, 0.125) + r0;
	r1.xy = texcoord.xy + texel.xy;
	r1 = tex.Sample(s, r1.xy);
	o = r1 * float4(0.0625, 0.0625, 0.0625, 0.0625) + r0;

	return o;
}
