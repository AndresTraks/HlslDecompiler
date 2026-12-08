float4 tangent;
float4 binormal;
float4 light;
float4 eye;

struct VS_IN
{
	float3 normal : NORMAL;
	float4 position : POSITION;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 light : LIGHT;
	float3 view : VIEW;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	int4 r0;
	float4 r1;
	float3 r2;
	float3 r3;
	float3 r4;
	float3 r5;
	o.sv_position = i.position;
	r0.x = asint(dot(i.normal.xyz, i.normal.xyz));
	r0.x = asint(rsqrt(asfloat(r0.x)));
	r0.xyz = asint(asfloat(r0.xxx) * i.normal.xyz);
	r1.xyz = asfloat(r0.zxy) * tangent.yzx;
	r1.xyz = asfloat(r0.yzx) * tangent.zxy + -(r1.xyz);
	r0.w = asint(dot(r1.xyz, r1.xyz));
	r0.w = asint(rsqrt(asfloat(r0.w)));
	r1.xyz = asfloat(r0.www) * r1.xyz;
	r2 = asfloat(r0.yzx) * r1.zxy;
	r2 = r1.yzx * asfloat(r0.zxy) + -(r2.xyz);
	r3 = asfloat(r0.zxy) * binormal.yzx;
	r3 = asfloat(r0.yzx) * binormal.zxy + -(r3.xyz);
	r0.w = asint(dot(r3.xyz, r3.xyz));
	r0.w = asint(rsqrt(asfloat(r0.w)));
	r3 = asfloat(r0.www) * r3.xyz;
	r0.w = asint(dot(asfloat(r0.xyz), tangent.xyz));
	r1.w = dot(asfloat(r0.xyz), binormal.xyz);
	r0.w = (abs(asfloat(r0.w)) < abs(r1.w)) ? -1 : 0;
	r2 = (r0.www != 0) ? r2.xyz : r3.xyz;
	r4 = -(i.position.xyz) + light.xyz;
	o.light.x = dot(r2.xyz, r4.xyz);
	r5 = asfloat(r0.yzx) * r3.zxy;
	r3 = r3.yzx * asfloat(r0.zxy) + -(r5.xyz);
	r1.xyz = (r0.www != 0) ? r1.xyz : r3.xyz;
	o.light.y = dot(r1.xyz, r4.xyz);
	o.light.z = dot(asfloat(r0.xyz), r4.xyz);
	r3 = -(i.position.xyz) + eye.xyz;
	o.view.x = dot(r2.xyz, r3.xyz);
	o.view.y = dot(r1.xyz, r3.xyz);
	o.view.z = dot(asfloat(r0.xyz), r3.xyz);

	return o;
}
