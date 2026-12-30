float radius;

SamplerComparisonState cmp;
Texture2D<float> shadowMap;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = radius * float4(-0.939999998, -0.400000006, 0.939999998, -0.769999981) + i.texcoord.xyxy;
	r0.x = shadowMap.SampleCmpLevelZero(cmp, r0.xy, i.texcoord.z);
	r0.y = shadowMap.SampleCmpLevelZero(cmp, r0.zw, i.texcoord.z);
	r0.x = r0.y + r0.x;
	r1 = radius * float4(-0.0900000036, -0.930000007, 0.340000004, 0.289999992) + i.texcoord.xyxy;
	r0.y = shadowMap.SampleCmpLevelZero(cmp, r1.xy, i.texcoord.z);
	r0.z = shadowMap.SampleCmpLevelZero(cmp, r1.zw, i.texcoord.z);
	r0.x = r0.y + r0.x;
	r0.x = r0.z + r0.x;
	r1 = radius * float4(-0.910000026, 0.460000008, -0.810000002, -0.879999995) + i.texcoord.xyxy;
	r0.y = shadowMap.SampleCmpLevelZero(cmp, r1.xy, i.texcoord.z);
	r0.z = shadowMap.SampleCmpLevelZero(cmp, r1.zw, i.texcoord.z);
	r0.x = r0.y + r0.x;
	r0.x = r0.z + r0.x;
	r1 = radius * float4(-0.379999995, 0.280000001, 0.970000029, 0.75) + i.texcoord.xyxy;
	r0.y = shadowMap.SampleCmpLevelZero(cmp, r1.xy, i.texcoord.z);
	r0.z = shadowMap.SampleCmpLevelZero(cmp, r1.zw, i.texcoord.z);
	r0.x = r0.y + r0.x;
	r0.x = r0.z + r0.x;
	o = r0.x * float4(0.125, 0.125, 0.125, 0.125);

	return o;
}
