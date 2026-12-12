float4x4 world;
float4x4 viewProjection;
float3x3 normalMatrix;
row_major float3x3 basis;
float2x2 uvTransform;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
	float4 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 position : POSITION;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	float4 r1;
	float3 r2;
	r0.x = dot(i.position, transpose(world)[0]);
	r0.y = dot(i.position, transpose(world)[1]);
	r0.z = dot(i.position, transpose(world)[2]);
	r0.w = dot(i.position, transpose(world)[3]);
	o.position.x = dot(r0, transpose(viewProjection)[0]);
	o.position.y = dot(r0, transpose(viewProjection)[1]);
	o.position.z = dot(r0, transpose(viewProjection)[2]);
	o.position.w = dot(r0, transpose(viewProjection)[3]);
	r0.xyz = transpose(normalMatrix)[1].xyz;
	r1.xyz = r0.zxy * transpose(normalMatrix)[2].yzx;
	r0.xyz = r0.yzx * transpose(normalMatrix)[2].zxy + -r1.xyz;
	r0.x = dot(r0.xyz, transpose(normalMatrix)[0].xyz);
	r0.x = 1 / r0.x;
	r1.x = dot(i.normal.xyz, transpose(normalMatrix)[0].xyz);
	r1.y = dot(i.normal.xyz, transpose(normalMatrix)[1].xyz);
	r1.z = dot(i.normal.xyz, transpose(normalMatrix)[2].xyz);
	o.normal = r0.xxx * r1.xyz;
	r0.xy = transpose(uvTransform)[0].xy * i.texcoord.xy;
	r0.x = r0.y + r0.x;
	r0.zw = transpose(uvTransform)[1].xy * i.texcoord.xy;
	r0.y = r0.w + r0.z;
	r1.xy = transpose(uvTransform)[0].xy;
	r0.z = r1.y * transpose(uvTransform)[1].x;
	r0.z = r1.x * transpose(uvTransform)[1].y + -r0.z;
	o.texcoord = r0.zz * r0.xy;
	r0 = transpose(world)[2];
	r1.xyz = r0.yzx * transpose(world)[1].zxy;
	r1.xyz = transpose(world)[1].yzx * r0.zxy + -r1.xyz;
	r1.x = dot(r1.xyz, transpose(world)[0].xyz);
	r1.x = (r1.x < 0) ? 1 : 0;
	o.texcoord1.x = r1.x * -2 + 1;
	r1.xyz = r0.wyz * transpose(world)[3].zwy;
	r1.xyz = r0.zwy * transpose(world)[3].wyz + -r1.xyz;
	r1.x = dot(r1.xyz, transpose(world)[1].yzw);
	r2 = r0.zwx * transpose(world)[3].wxz;
	r2 = r0.wxz * transpose(world)[3].zwx + -r2.xyz;
	r1.y = dot(r2.xyz, transpose(world)[1].xzw);
	r2 = r0.wxy * transpose(world)[3].ywx;
	r2 = r0.ywx * transpose(world)[3].wxy + -r2.xyz;
	r1.z = dot(r2.xyz, transpose(world)[1].xyw);
	r2 = r0.yzx * transpose(world)[3].zxy;
	r0.xyz = r0.zxy * transpose(world)[3].yzx + -r2.xyz;
	r1.w = dot(r0.xyz, transpose(world)[1].xyz);
	r0.x = dot(r1, transpose(world)[0]);
	r1.xyz = basis[1].xyz;
	r0.yzw = r1.zxy * basis[2].yzx;
	r0.yzw = r1.yzx * basis[2].zxy + -r0.yzw;
	r0.y = dot(r0.yzw, basis[0].xyz);
	o.texcoord1.y = r0.x + r0.y;

	return o;
}
