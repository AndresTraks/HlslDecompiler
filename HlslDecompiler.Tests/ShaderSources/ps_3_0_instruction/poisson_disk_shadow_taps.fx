float texelRadius;
sampler2D shadow;

float4 main(float3 texcoord : TEXCOORD) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.x = texelRadius.x;
	r1 = r0.x * float4(-0.6, 0.2, 0.3, 0.7) + texcoord.xyxy;
	r2 = tex2D(shadow, r1.xy);
	r1 = tex2D(shadow, r1.zw);
	r0.y = -r1.x + texcoord.z;
	r0.z = -r2.x + texcoord.z;
	r0.yz = (r0.yz >= 0) ? 0 : 1;
	r0.y = r0.y + r0.z;
	r1 = r0.x * float4(0.8, -0.1, -0.2, -0.9) + texcoord.xyxy;
	r2 = tex2D(shadow, r1.xy);
	r1 = tex2D(shadow, r1.zw);
	r0.z = -r1.x + texcoord.z;
	r0.w = -r2.x + texcoord.z;
	r0.zw = (r0.zw >= 0) ? 0 : 1;
	r0.y = r0.w + r0.y;
	r0.y = r0.z + r0.y;
	r1 = r0.x * float4(0.1, 0.1, -0.7, -0.5) + texcoord.xyxy;
	r2 = tex2D(shadow, r1.xy);
	r1 = tex2D(shadow, r1.zw);
	r0.x = -r1.x + texcoord.z;
	r0.z = -r2.x + texcoord.z;
	r0.xz = (r0.xz >= 0) ? 0 : 1;
	r0.y = r0.z + r0.y;
	r0.x = r0.x + r0.y;
	o = r0.x * 0.16666667;

	return o;
}
