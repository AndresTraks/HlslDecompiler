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
	r0 = texel.xyxy * float4(-2, 0, -1, 0) + texcoord.xyxy;
	r1 = tex.Sample(s, r0.xy);
	r0 = tex.Sample(s, r0.zw);
	r0 = log2(abs(r0));
	r0 = r0 * float4(2.20000005, 2.20000005, 2.20000005, 2.20000005);
	r0 = exp2(r0);
	r1 = log2(abs(r1));
	r1 = r1 * float4(2.20000005, 2.20000005, 2.20000005, 2.20000005);
	r1 = exp2(r1);
	r0 = r0 + r1;
	r1 = tex.Sample(s, texcoord.xy);
	r1 = log2(abs(r1));
	r1 = r1 * float4(2.20000005, 2.20000005, 2.20000005, 2.20000005);
	r1 = exp2(r1);
	r0 = r0 + r1;
	r1 = texel.xyxy * float4(1, 0, 2, 0) + texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r1 = log2(abs(r1));
	r1 = r1 * float4(2.20000005, 2.20000005, 2.20000005, 2.20000005);
	r1 = exp2(r1);
	r2 = log2(abs(r2));
	r2 = r2 * float4(2.20000005, 2.20000005, 2.20000005, 2.20000005);
	r2 = exp2(r2);
	r0 = r0 + r2;
	r0 = r1 + r0;
	o = r0 * float4(0.200000003, 0.200000003, 0.200000003, 0.200000003);

	return o;
}
