cbuffer cb : register(b0)
{
	float4 weights[7];
};

SamplerState lin;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = tex.SampleLevel(lin, texcoord.xy, 0, int2(0, -2));
	r0 = r0 * weights[1].x;
	r1 = tex.SampleLevel(lin, texcoord.xy, 0, int2(0, -3));
	r0 = r1 * weights[0].x + r0;
	r1 = tex.SampleLevel(lin, texcoord.xy, 0, int2(0, -1));
	r0 = r1 * weights[2].x + r0;
	r1 = tex.SampleLevel(lin, texcoord.xy, 0, int2(0, 0));
	r0 = r1 * weights[3].x + r0;
	r1 = tex.SampleLevel(lin, texcoord.xy, 0, int2(0, 1));
	r0 = r1 * weights[4].x + r0;
	r1 = tex.SampleLevel(lin, texcoord.xy, 0, int2(0, 2));
	r0 = r1 * weights[5].x + r0;
	r1 = tex.SampleLevel(lin, texcoord.xy, 0, int2(0, 3));
	o = r1 * weights[6].x + r0;

	return o;
}
