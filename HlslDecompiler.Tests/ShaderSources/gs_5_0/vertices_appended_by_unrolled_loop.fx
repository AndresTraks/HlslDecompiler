cbuffer C : register(b0)
{
	float4x4 viewProj;
	float4 plane;
};

struct GS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
};

struct GS_OUT0
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float sv_clipdistance : SV_ClipDistance;
};

struct GS_OUT1
{
	float3 position : POSITION;
};

[maxvertexcount(3)]
void main(triangle GS_IN i[3], inout PointStream<GS_OUT0> stream0, inout PointStream<GS_OUT1> stream1)
{
	GS_OUT0 o0;
	GS_OUT1 o1;

	[unroll]
	for (int i_ = 0; i_ < 3; i_++) {
		o0.sv_position = mul(float4(i[i_].position, 1), viewProj);
		o0.normal = i[i_].normal;
		o0.sv_clipdistance = dot(float4(i[i_].position, 1), plane);
		stream0.Append(o0);
	}
	o1.position = 0.333333343 * (i[0].position + i[1].position + i[2].position);
	stream1.Append(o1);
}
