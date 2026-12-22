cbuffer C : register(b0)
{
	float4x4 viewProj;
	float time;
	float4 waves[3];
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

VS_OUT main(float3 position : POSITION)
{
	VS_OUT o;

	float4 r0;
	float4 r1;
	float r2;
	r0.x = dot(waves[0].xy, position.xz);
	r0.x = r0.x * waves[0].z + time;
	float angle0 = r0.x;
	r0.x = sin(angle0);
	r1.x = cos(angle0);
	r0.x = r0.x * waves[0].w + position.y;
	r0.y = r1.x * waves[0].w;
	r0.y = r0.y * waves[0].z;
	r0.z = dot(waves[1].xy, position.xz);
	r0.z = r0.z * waves[1].z + time;
	r1.x = sin(r0.z);
	r2 = cos(r0.z);
	r0.x = r1.x * waves[1].w + r0.x;
	r0.z = r2.x * waves[1].w;
	r0.z = r0.z * waves[1].z;
	r0.zw = r0.zz * waves[1].xy;
	r0.yz = -(r0.yy) * waves[0].xy + -(r0.zw);
	r0.w = dot(waves[2].xy, position.xz);
	r0.w = r0.w * waves[2].z + time;
	r1.x = sin(r0.w);
	r2 = cos(r0.w);
	r1.y = r1.x * waves[2].w + r0.x;
	r0.x = r2.x * waves[2].w;
	r0.x = r0.x * waves[2].z;
	r0.xz = -(r0.xx) * waves[2].xy + r0.yz;
	r1.xz = position.xz;
	r1.w = 1;
	o.sv_position.x = dot(r1, transpose(viewProj)[0]);
	o.sv_position.y = dot(r1, transpose(viewProj)[1]);
	o.sv_position.z = dot(r1, transpose(viewProj)[2]);
	o.sv_position.w = dot(r1, transpose(viewProj)[3]);
	r0.y = 1;
	r0.w = dot(r0.xyz, r0.xyz);
	r0.w = rsqrt(r0.w);
	o.normal = r0.www * r0.xyz;

	return o;
}
