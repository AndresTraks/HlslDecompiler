Texture2DMS<float4, 4> scene;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	float4 r1;
	float4 r2;
	float r3;
	r0.xy = (int2)sv_position.xy;
	r0.zw = int2(0, 0);
	r1 = scene.Load(r0.xy, 0);
	r2.x = max(r1.z, r1.y);
	r2.x = max(r1.x, r2.x);
	r2.x = r2.x + 1;
	r1 = r1 / r2.x;
	r2 = scene.Load(r0.xy, 1);
	r3 = max(r2.z, r2.y);
	r3 = max(r2.x, r3.x);
	r3 = r3.x + 1;
	r2 = r2 / r3.x;
	r1 = r1 + r2;
	r2 = scene.Load(r0.xy, 2);
	r0 = asint(scene.Load(r0.xy, 3));
	r3 = max(r2.z, r2.y);
	r3 = max(r2.x, r3.x);
	r3 = r3.x + 1;
	r2 = r2 / r3.x;
	r1 = r1 + r2;
	r2.x = max(asfloat(r0.z), asfloat(r0.y));
	r2.x = max(asfloat(r0.x), r2.x);
	r2.x = r2.x + 1;
	r0 = asint(asfloat(r0) / r2.x);
	r0 = asint(asfloat(r0) + r1);
	r0 = asint(asfloat(r0) * float4(0.25, 0.25, 0.25, 0.25));
	r1.x = max(asfloat(r0.z), asfloat(r0.y));
	r1.x = max(asfloat(r0.x), r1.x);
	r1.x = -(r1.x) + 1;
	o = asfloat(r0) / r1.x;

	return o;
}
