cbuffer C : register(b0)
{
	float4x4 cascade[4];
	float4 splits;
};

SamplerComparisonState cs;
Texture2DArray shadow;

struct PS_IN
{
	float3 position : POSITION;
	float texcoord : TEXCOORD;
};

float main(PS_IN i) : SV_Target
{
	float o;

	int4 r0;
	float3 r1;
	float4 r2;
	float2 r3;
	r0 = (splits < i.texcoord) ? -1 : 0;
	r0 = r0 & int4(1065353216, 1065353216, 1065353216, 1065353216);
	r0.x = asint(dot(asfloat(r0), float4(1, 1, 1, 1)));
	r0.x = (int)asfloat(r0.x);
	r0.x = min(r0.x, 3);
	r1.z = (float)r0.x;
	r0.x = r0.x << 2;
	r2.xyz = i.position.xyz;
	r2.w = 1;
	r3.x = dot(r2, transpose(cascade[r0.x / 4])[0]);
	r3.y = dot(r2, transpose(cascade[r0.x / 4])[1]);
	r0.x = asint(dot(r2, transpose(cascade[r0.x / 4])[2]));
	r1.xy = r3.xy * float2(0.5, -0.5) + float2(0.5, 0.5);
	o = shadow.SampleCmpLevelZero(cs, r1.xyz, asfloat(r0.x));

	return o;
}
