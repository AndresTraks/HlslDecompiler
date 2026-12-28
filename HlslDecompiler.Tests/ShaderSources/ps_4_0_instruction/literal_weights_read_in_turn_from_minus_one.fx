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
	r0 = r0 * float4(0.400000006, 0.400000006, 0.400000006, 0.400000006);
	r1 = texel.xyxy * float4(-1, 0, 1, 0) + texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r0 = r2 * float4(0.0500000007, 0.0500000007, 0.0500000007, 0.0500000007) + r0;
	r0 = r1 * float4(0.300000012, 0.300000012, 0.300000012, 0.300000012) + r0;
	r1 = texel.xyxy * float4(2, 0, 3, 0) + texcoord.xyxy;
	r2 = tex.Sample(s, r1.xy);
	r1 = tex.Sample(s, r1.zw);
	r0 = r2 * float4(0.150000006, 0.150000006, 0.150000006, 0.150000006) + r0;
	o = r1 * float4(0.100000001, 0.100000001, 0.100000001, 0.100000001) + r0;

	return o;
}
