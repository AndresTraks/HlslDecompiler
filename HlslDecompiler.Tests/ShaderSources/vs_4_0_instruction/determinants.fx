float4x4 world;
float4x4 viewProjection;
float3x3 normalMatrix;
row_major float3x3 basis;
float2x2 uvTransform;

struct VS_IN
{
	float4 position : POSITION;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
	float2 texcoord : TEXCOORD;
	float2 texcoord1 : TEXCOORD1;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	int4 r0;
	float3 r1;
	r0.x = asint(dot(i.position, transpose(world)[0]));
	r0.y = asint(dot(i.position, transpose(world)[1]));
	r0.z = asint(dot(i.position, transpose(world)[2]));
	r0.w = asint(dot(i.position, transpose(world)[3]));
	o.sv_position.x = dot(asfloat(r0), transpose(viewProjection)[0]);
	o.sv_position.y = dot(asfloat(r0), transpose(viewProjection)[1]);
	o.sv_position.z = dot(asfloat(r0), transpose(viewProjection)[2]);
	o.sv_position.w = dot(asfloat(r0), transpose(viewProjection)[3]);
	r0.xyz = asint(transpose(normalMatrix)[1].zxy * transpose(normalMatrix)[2].yzx);
	r0.xyz = asint(transpose(normalMatrix)[1].yzx * transpose(normalMatrix)[2].zxy + -(asfloat(r0.xyz)));
	r0.x = asint(dot(asfloat(r0.xyz), transpose(normalMatrix)[0].xyz));
	r1.x = dot(i.normal.xyz, transpose(normalMatrix)[0].xyz);
	r1.y = dot(i.normal.xyz, transpose(normalMatrix)[1].xyz);
	r1.z = dot(i.normal.xyz, transpose(normalMatrix)[2].xyz);
	o.normal = r1.xyz / asfloat(r0.xxx);
	r0.xyz = asint(transpose(world)[2].wyz * transpose(world)[3].zwy);
	r0.xyz = asint(transpose(world)[2].zwy * transpose(world)[3].wyz + -(asfloat(r0.xyz)));
	r0.x = asint(dot(asfloat(r0.xyz), transpose(world)[1].yzw));
	r1 = transpose(world)[2].zwx * transpose(world)[3].wxz;
	r1 = transpose(world)[2].wxz * transpose(world)[3].zwx + -(r1.xyz);
	r0.y = asint(dot(r1.xyz, transpose(world)[1].xzw));
	r1 = transpose(world)[2].wxy * transpose(world)[3].ywx;
	r1 = transpose(world)[2].ywx * transpose(world)[3].wxy + -(r1.xyz);
	r0.z = asint(dot(r1.xyz, transpose(world)[1].xyw));
	r1 = transpose(world)[2].yzx * transpose(world)[3].zxy;
	r1 = transpose(world)[2].zxy * transpose(world)[3].yzx + -(r1.xyz);
	r0.w = asint(dot(r1.xyz, transpose(world)[1].xyz));
	r0.x = asint(dot(asfloat(r0), transpose(world)[0]));
	r0.yzw = asint(basis[1].zxy * basis[2].yzx);
	r0.yzw = asint(basis[1].yzx * basis[2].zxy + -(asfloat(r0.yzw)));
	r0.y = asint(dot(asfloat(r0.yzw), basis[0].xyz));
	o.texcoord1.y = asfloat(r0.x) + asfloat(r0.y);
	r0.x = asint(transpose(uvTransform)[0].y * transpose(uvTransform)[1].x);
	r0.x = asint(transpose(uvTransform)[0].x * transpose(uvTransform)[1].y + -(asfloat(r0.x)));
	r1.x = dot(i.texcoord.xy, transpose(uvTransform)[0].xy);
	r1.y = dot(i.texcoord.xy, transpose(uvTransform)[1].xy);
	o.texcoord = asfloat(r0.xx) * r1.xy;
	r0.xyz = asint(transpose(world)[1].zxy * transpose(world)[2].yzx);
	r0.xyz = asint(transpose(world)[1].yzx * transpose(world)[2].zxy + -(asfloat(r0.xyz)));
	r0.x = asint(dot(asfloat(r0.xyz), transpose(world)[0].xyz));
	r0.x = (asfloat(r0.x) < 0) ? -1 : 0;
	o.texcoord1.x = (r0.x != 0) ? -1 : 1;

	return o;
}
