cbuffer C : register(b0)
{
	float4x4 world;
	float4x4 viewProj;
	float4 clipPlane;
};

struct VS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
	uint sv_vertexid : SV_VertexID;
	uint sv_instanceid : SV_InstanceID;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float sv_clipdistance : SV_ClipDistance;
	float3 normal : NORMAL;
	uint id : ID;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	int4 r0;
	float4 r1;
	r0.x = i.sv_instanceid & 7;
	r0.y = (uint)i.sv_instanceid >> 3;
	r0.xz = asint((float2)(uint2)r0.xy);
	r0.xz = asint(asfloat(r0.xz) + asfloat(r0.xz));
	r0.yw = int2(0, 1065353216);
	r0.xyz = asint(asfloat(r0.xyz) + i.position.xyz);
	r1.x = dot(asfloat(r0), transpose(world)[0]);
	r1.y = dot(asfloat(r0), transpose(world)[1]);
	r1.z = dot(asfloat(r0), transpose(world)[2]);
	r1.w = dot(asfloat(r0), transpose(world)[3]);
	o.sv_position.x = dot(r1, transpose(viewProj)[0]);
	o.sv_position.y = dot(r1, transpose(viewProj)[1]);
	o.sv_position.z = dot(r1, transpose(viewProj)[2]);
	o.sv_position.w = dot(r1, transpose(viewProj)[3]);
	o.sv_clipdistance = dot(r1, clipPlane);
	o.normal.x = dot(i.normal.xyz, transpose(world)[0].xyz);
	o.normal.y = dot(i.normal.xyz, transpose(world)[1].xyz);
	o.normal.z = dot(i.normal.xyz, transpose(world)[2].xyz);
	r0.x = i.sv_instanceid << 16;
	o.id = r0.x | i.sv_vertexid;

	return o;
}
