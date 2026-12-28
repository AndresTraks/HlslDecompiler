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
	float3 r5;
	r0.yw = float2(2, 3);
	r1.x = 0;
	r1.y = (r1.x < lightCount.x) ? 1 : 0;
	r2.x = dot(i.normal.xyz, transpose(world)[0].xyz);
	r2.y = dot(i.normal.xyz, transpose(world)[1].xyz);
	r2.z = dot(i.normal.xyz, transpose(world)[2].xyz);
	r3 = normalize(r2.xyz);
	r2.x = dot(i.position, transpose(world)[0]);
	r2.y = dot(i.position, transpose(world)[1]);
	r2.z = dot(i.position, transpose(world)[2]);
	r4 = -r2.xyz + lightPos[1].xyz;
	r5 = normalize(r4.xyz);
	r1.z = saturate(dot(r3.xyz, r5.xyz));
	r4 = -r2.xyz + lightPos[0].xyz;
	r5 = normalize(r4.xyz);
	r1.w = saturate(dot(r3.xyz, r5.xyz));
	r0.x = r1.y * r1.w + r1.z;
	r1.x = r1.w * r1.y;
	r1.z = (r1.y < lightCount.x) ? 1 : 0;
	r4.xy = lerp(r1.xy, r0.xy, r1.zz);
	r1.xyw = -r2.xyz + lightPos[2].xyz;
	r5 = normalize(r1.xyw);
	r0.x = saturate(dot(r3.xyz, r5.xyz));
	r0.z = r0.x + r4.x;
	r0.x = (r4.y < lightCount.x) ? 1 : 0;
	r0.x = r0.x * r1.z;
	r1.xy = lerp(r4.xy, r0.zw, r0.xx);
	r0.y = (r1.y < lightCount.x) ? 1 : 0;
	r0.x = r0.y * r0.x;
	r0.yzw = -r2.xyz + lightPos[3].xyz;
	r4 = normalize(r0.yzw);
	r0.y = saturate(dot(r3.xyz, r4.xyz));
	o.color = r0.x * r0.y + r1.x;
	r2.w = 1;
	o.position.x = dot(r2, transpose(viewProj)[0]);
	o.position.y = dot(r2, transpose(viewProj)[1]);
	o.position.z = dot(r2, transpose(viewProj)[2]);
	o.position.w = dot(r2, transpose(viewProj)[3]);
	o.color1 = 0;

	return o;
}
