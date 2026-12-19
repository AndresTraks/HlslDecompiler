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
	float3 t0 = i.weights.x * mul(sk.joints[i.joints.x].m, float4(i.position, 1)) * sk.joints[i.joints.x].weight + i.weights.y * mul(sk.joints[i.joints.y].m, float4(i.position, 1)) * sk.joints[i.joints.y].weight + i.weights.z * mul(sk.joints[i.joints.z].m, float4(i.position, 1)) * sk.joints[i.joints.z].weight + i.weights.w * mul(sk.joints[i.joints.w].m, float4(i.position, 1)) * sk.joints[i.joints.w].weight;
	return mul(float4(t0, 1), vp) * sk.tint.w;
}
