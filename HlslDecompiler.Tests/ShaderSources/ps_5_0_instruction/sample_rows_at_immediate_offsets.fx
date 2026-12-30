SamplerState lin;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0 = tex.Sample(lin, texcoord.xy, int2(0, -3));
	r1 = tex.Sample(lin, texcoord.xy, int2(0, -2));
	r0 = r0 + r1;
	r1 = tex.Sample(lin, texcoord.xy, int2(0, -1));
	r0 = r0 + r1;
	r1 = tex.Sample(lin, texcoord.xy, int2(0, 0));
	r0 = r0 + r1;
	r1 = tex.Sample(lin, texcoord.xy, int2(0, 1));
	r0 = r0 + r1;
	r1 = tex.Sample(lin, texcoord.xy, int2(0, 2));
	r0 = r0 + r1;
	r1 = tex.Sample(lin, texcoord.xy, int2(0, 3));
	r0 = r0 + r1;
	r1 = tex.SampleLevel(lin, texcoord.xy, 1, int2(-4, 0));
	r2 = tex.SampleLevel(lin, texcoord.xy, 1, int2(-2, 0));
	r1 = r1 + r2;
	r2 = tex.SampleLevel(lin, texcoord.xy, 1, int2(0, 0));
	r1 = r1 + r2;
	r2 = tex.SampleLevel(lin, texcoord.xy, 1, int2(2, 0));
	r1 = r1 + r2;
	r2 = tex.SampleLevel(lin, texcoord.xy, 1, int2(4, 0));
	r1 = r1 + r2;
	r1 = r1 * float4(0.200000003, 0.200000003, 0.200000003, 0.200000003);
	o = r0 * float4(0.142857149, 0.142857149, 0.142857149, 0.142857149) + r1;

	return o;
}
