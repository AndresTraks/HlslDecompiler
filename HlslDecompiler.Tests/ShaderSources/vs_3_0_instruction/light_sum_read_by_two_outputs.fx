float4x4 viewProj;
float3 lightPos[4];
float4x4 world;
float lightCount;
float scale;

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
	float3 r1;
	float3 r2;
	float3 r3;
	float4 r4;
	float3 r5;
	r0.w = 1;
	r0.x = dot(i.position, transpose(world)[0]);
	r0.y = dot(i.position, transpose(world)[1]);
	r0.z = dot(i.position, transpose(world)[2]);
	o.position.x = dot(r0, transpose(viewProj)[0]);
	o.position.y = dot(r0, transpose(viewProj)[1]);
	o.position.z = dot(r0, transpose(viewProj)[2]);
	o.position.w = dot(r0, transpose(viewProj)[3]);
	r1.x = dot(i.normal.xyz, transpose(world)[0].xyz);
	r1.y = dot(i.normal.xyz, transpose(world)[1].xyz);
	r1.z = dot(i.normal.xyz, transpose(world)[2].xyz);
	r2 = normalize(r1.xyz);
	r1 = -r0.xyz + lightPos[1].xyz;
	r3 = normalize(r1.xyz);
	r0.w = saturate(dot(r2.xyz, r3.xyz));
	r1 = -r0.xyz + lightPos[0].xyz;
	r3 = normalize(r1.xyz);
	r1.x = saturate(dot(r2.xyz, r3.xyz));
	r3.x = 0;
	r3.y = (r3.x < lightCount.x) ? 1 : 0;
	r4.x = r3.y * r1.x + r0.w;
	r3.x = r1.x * r3.y;
	r4.yw = float2(2, 3);
	r0.w = (r3.y < lightCount.x) ? 1 : 0;
	r1.xy = lerp(r3.xy, r4.xy, r0.ww);
	r3 = -r0.xyz + lightPos[2].xyz;
	r0.xyz = -r0.xyz + lightPos[3].xyz;
	r5 = normalize(r0.xyz);
	r0.x = saturate(dot(r2.xyz, r5.xyz));
	r5 = normalize(r3.xyz);
	r0.y = saturate(dot(r2.xyz, r5.xyz));
	r4.z = r0.y + r1.x;
	r0.y = (r1.y < lightCount.x) ? 1 : 0;
	r0.y = r0.y * r0.w;
	r2.xy = lerp(r1.xy, r4.zw, r0.yy);
	r0.z = (r2.y < lightCount.x) ? 1 : 0;
	r0.y = r0.z * r0.y;
	r0 = r0.y * r0.x + r2.x;
	o.color1 = r0.w * scale.x;
	o.color = r0;

	return o;
}
