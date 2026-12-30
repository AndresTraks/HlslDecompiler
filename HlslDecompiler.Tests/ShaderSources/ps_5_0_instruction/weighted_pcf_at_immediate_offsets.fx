cbuffer cb : register(b0)
{
	float4 kernel[9];
};

SamplerComparisonState cmp;
Texture2D<float> shadow;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float texcoord1 : TEXCOORD1;
};

float main(PS_IN i) : SV_Target
{
	float o;

	float2 r0;
	r0.x = shadow.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord1, int2(0, -1));
	r0.x = r0.x * kernel[1].x;
	r0.y = shadow.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord1, int2(-1, -1));
	r0.x = r0.y * kernel[0].x + r0.x;
	r0.y = shadow.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord1, int2(1, -1));
	r0.x = r0.y * kernel[2].x + r0.x;
	r0.y = shadow.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord1, int2(-1, 0));
	r0.x = r0.y * kernel[3].x + r0.x;
	r0.y = shadow.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord1, int2(0, 0));
	r0.x = r0.y * kernel[4].x + r0.x;
	r0.y = shadow.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord1, int2(1, 0));
	r0.x = r0.y * kernel[5].x + r0.x;
	r0.y = shadow.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord1, int2(-1, 1));
	r0.x = r0.y * kernel[6].x + r0.x;
	r0.y = shadow.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord1, int2(0, 1));
	r0.x = r0.y * kernel[7].x + r0.x;
	r0.y = shadow.SampleCmpLevelZero(cmp, i.texcoord.xy, i.texcoord1, int2(1, 1));
	o = r0.y * kernel[8].x + r0.x;

	return o;
}
