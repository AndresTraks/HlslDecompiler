float4x4 viewProj;
float3 lightPos[4];
float4x4 world;
float lightCount;

struct VS_IN
{
	float4 position : POSITION;
	float4 normal : NORMAL;
};

struct VS_OUT
{
	float4 position : POSITION;
	float4 color : COLOR;
	float4 color1 : COLOR1;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	float4 r1;
	float4 r2;
	float3 r3;
	float3 r4;
	r0.x = 0;
	r0.x = (r0.x < lightCount.x) ? 1 : 0;
	r0.y = (r0.x < lightCount.x) ? 1 : 0;
	r1.x = lerp(r0.x, 2, r0.y);
	r0.z = (r1.x < lightCount.x) ? 1 : 0;
	r0.z = r0.z * r0.y;
	r2.x = lerp(r1.x, 3, r0.z);
	r0.w = (r2.x < lightCount.x) ? 1 : 0;
	r0.w = r0.w * r0.z;
	r1.x = dot(i.normal.xyz, transpose(world)[0].xyz);
	r1.y = dot(i.normal.xyz, transpose(world)[1].xyz);
	r1.z = dot(i.normal.xyz, transpose(world)[2].xyz);
	r2.xyz = normalize(r1.xyz);
	r1.x = dot(i.position, transpose(world)[0]);
	r1.y = dot(i.position, transpose(world)[1]);
	r1.z = dot(i.position, transpose(world)[2]);
	r3 = -r1.xyz + lightPos[1].xyz;
	r4 = normalize(r3.xyz);
	r2.w = saturate(dot(r2.xyz, r4.xyz));
	r0.y = r0.y * r2.w;
	r3 = -r1.xyz + lightPos[0].xyz;
	r4 = normalize(r3.xyz);
	r2.w = saturate(dot(r2.xyz, r4.xyz));
	r0.x = r0.x * r2.w + r0.y;
	r3 = -r1.xyz + lightPos[2].xyz;
	r4 = normalize(r3.xyz);
	r0.y = saturate(dot(r2.xyz, r4.xyz));
	r0.x = r0.z * r0.y + r0.x;
	r3 = -r1.xyz + lightPos[3].xyz;
	r4 = normalize(r3.xyz);
	r0.y = saturate(dot(r2.xyz, r4.xyz));
	o.color = r0.w * r0.y + r0.x;
	r1.w = 1;
	o.position.x = dot(r1, transpose(viewProj)[0]);
	o.position.y = dot(r1, transpose(viewProj)[1]);
	o.position.z = dot(r1, transpose(viewProj)[2]);
	o.position.w = dot(r1, transpose(viewProj)[3]);
	o.color1 = 0;

	return o;
}
