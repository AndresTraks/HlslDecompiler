cbuffer Shadow : register(b0)
{
	float4x4 lightViewProj;
	float2 shadowTexel;
	float bias;
	float pad;
};

SamplerComparisonState cmp;
Texture2D<float> shadowMap;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 position : POSITION;
};

float main(PS_IN i) : SV_Target
{
	float o;

	int4 r0;
	int4 r1;
	r0.xyz = asint(i.position.xyz);
	r0.w = 1065353216;
	r1.x = asint(dot(asfloat(r0), transpose(lightViewProj)[0]));
	r1.y = asint(dot(asfloat(r0), transpose(lightViewProj)[1]));
	r1.z = asint(dot(asfloat(r0), transpose(lightViewProj)[2]));
	r0.x = asint(dot(asfloat(r0), transpose(lightViewProj)[3]));
	r0.xyz = asint(asfloat(r1.xyz) / asfloat(r0.xxx));
	r0.xy = asint(asfloat(r0.xy) * float2(0.5, -0.5) + float2(0.5, 0.5));
	r1.xy = (asfloat(r0.xy) < float2(0, 0)) ? -1 : 0;
	r0.w = r1.y | r1.x;
	r1.xy = (float2(1, 1) < asfloat(r0.xy)) ? -1 : 0;
	r1.x = r1.y | r1.x;
	r0.w = r0.w | r1.x;
	if (r0.w != 0) {
		o = 1;
		return o;
	}
	r1.xy = asint(asfloat(r0.xy) + -(shadowTexel.xy));
	r0.z = asint(asfloat(r0.z) + -(bias));
	r0.w = asint(shadowMap.SampleCmpLevelZero(cmp, asfloat(r1.xy), asfloat(r0.z)));
	r1 = asint(shadowTexel.xyxy * float4(0, -1, 1, -1) + asfloat(r0.xyxy));
	r1.x = asint(shadowMap.SampleCmpLevelZero(cmp, asfloat(r1.xy), asfloat(r0.z)));
	r0.w = asint(asfloat(r0.w) + asfloat(r1.x));
	r1.x = asint(shadowMap.SampleCmpLevelZero(cmp, asfloat(r1.zw), asfloat(r0.z)));
	r0.w = asint(asfloat(r0.w) + asfloat(r1.x));
	r1 = asint(shadowTexel.xyxy * float4(-1, 0, 1, 0) + asfloat(r0.xyxy));
	r1.x = asint(shadowMap.SampleCmpLevelZero(cmp, asfloat(r1.xy), asfloat(r0.z)));
	r0.w = asint(asfloat(r0.w) + asfloat(r1.x));
	r1.x = asint(shadowMap.SampleCmpLevelZero(cmp, asfloat(r0.xy), asfloat(r0.z)));
	r0.w = asint(asfloat(r0.w) + asfloat(r1.x));
	r1.x = asint(shadowMap.SampleCmpLevelZero(cmp, asfloat(r1.zw), asfloat(r0.z)));
	r0.w = asint(asfloat(r0.w) + asfloat(r1.x));
	r1 = asint(shadowTexel.xyxy * float4(-1, 1, 0, 1) + asfloat(r0.xyxy));
	r1.x = asint(shadowMap.SampleCmpLevelZero(cmp, asfloat(r1.xy), asfloat(r0.z)));
	r0.w = asint(asfloat(r0.w) + asfloat(r1.x));
	r1.x = asint(shadowMap.SampleCmpLevelZero(cmp, asfloat(r1.zw), asfloat(r0.z)));
	r0.w = asint(asfloat(r0.w) + asfloat(r1.x));
	r0.xy = asint(asfloat(r0.xy) + shadowTexel.xy);
	r0.x = asint(shadowMap.SampleCmpLevelZero(cmp, asfloat(r0.xy), asfloat(r0.z)));
	r0.x = asint(asfloat(r0.x) + asfloat(r0.w));
	o = asfloat(r0.x) * 0.111111112;

	return o;
}
