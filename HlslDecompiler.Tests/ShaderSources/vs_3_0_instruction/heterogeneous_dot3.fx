float4x4 gWorldViewInverse;

struct VS_IN
{
	float4 position : POSITION;
	float4 texcoord : TEXCOORD;
};

float4 main(VS_IN i) : POSITION
{
	float4 o;

	float3 r0;
	float4 r1;
	float3 r2;
	r0.x = transpose(gWorldViewInverse)[0].w;
	r0.y = transpose(gWorldViewInverse)[1].w;
	r0.z = transpose(gWorldViewInverse)[2].w;
	r1 = i.position.xyzx * float4(1, 1, 1, 0) + float4(0, 0, 0, 1);
	r2.x = dot(r1, transpose(gWorldViewInverse)[0]);
	r2.y = dot(r1, transpose(gWorldViewInverse)[1]);
	r2.z = dot(r1, transpose(gWorldViewInverse)[2]);
	r0 = r0.xyz + -r2.xyz;
	r1.x = dot(i.texcoord, transpose(gWorldViewInverse)[0]);
	r1.y = dot(i.texcoord, transpose(gWorldViewInverse)[1]);
	r1.z = dot(i.texcoord, transpose(gWorldViewInverse)[2]);
	o.x = dot(r1.xyz, r0.xyz);
	o.yzw = 0;

	return o;
}
