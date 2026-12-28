struct Joint
{
	row_major float3x4 m;
	float weight;
};

struct Skel
{
	Joint joints[16];
	float4 tint;
};

cbuffer S : register(b0)
{
	Skel sk;
	float4x4 vp;
};

struct VS_IN
{
	float3 position : POSITION;
	uint4 joints : JOINTS;
	float4 weights : WEIGHTS;
};

float4 main(VS_IN i) : SV_Position
{
	float3 t0 = 0;
	[unroll]
	for (int j = 0; j < 4; j++) {
		uint t1 = i.joints[j];
		t0 += i.weights[j] * mul(sk.joints[t1].m, float4(i.position, 1)) * sk.joints[t1].weight;
	}
	return mul(float4(t0, 1), vp) * sk.tint.w;
}
