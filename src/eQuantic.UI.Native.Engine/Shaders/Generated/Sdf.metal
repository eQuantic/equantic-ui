#include <metal_stdlib>
#include <metal_math>
#include <metal_texture>
using namespace metal;

#line 90 "core"
struct vertexOutput_0
{
    float4 output_0 [[position]];
};


#line 8 "Sdf.slang"
struct DrawUniforms_0
{
    float4 inv0_0;
    float4 inv1_0;
    float4 rect_0;
    float4 radii_0;
    float4 colorA_0;
    float4 colorB_0;
    float4 gradient_0;
    float4 flags_0;
    float4 clipRect_0;
    float4 clipRadii_0;
};


#line 1084 "core"
struct KernelContext_0
{
    DrawUniforms_0 constant* u_0;
    texture2d<float, access::sample> colorTexture_0;
    texture2d<float, access::sample> coverageTexture_0;
    sampler textureSampler_0;
};


#line 174 "Sdf.slang"
[[vertex]] vertexOutput_0 fullscreen_vertex(uint vid_0 [[vertex_id]], DrawUniforms_0 constant* u_1 [[buffer(0)]], texture2d<float, access::sample> colorTexture_1 [[texture(1)]], texture2d<float, access::sample> coverageTexture_1 [[texture(0)]], sampler textureSampler_1 [[sampler(0)]])
{

#line 174
    thread KernelContext_0 kernelContext_0;

#line 174
    (&kernelContext_0)->u_0 = u_1;

#line 174
    (&kernelContext_0)->colorTexture_0 = colorTexture_1;

#line 174
    (&kernelContext_0)->coverageTexture_0 = coverageTexture_1;

#line 174
    (&kernelContext_0)->textureSampler_0 = textureSampler_1;


    array<float2, int(3)> positions_0 = { float2(-1.0f, -1.0f), float2(3.0f, -1.0f), float2(-1.0f, 3.0f) };

#line 177
    vertexOutput_0 _S1 = { float4(positions_0[vid_0], 0.0f, 1.0f) };
    return _S1;
}


#line 136
float sdAnnularSector_0(float2 p_0, float innerRadius_0, float outerRadius_0, float startAngle_0, float endAngle_0, float rounding_0)
{

    float rIn_0 = innerRadius_0 + rounding_0;
    float rOut_0 = outerRadius_0 - rounding_0;
    float mid_0 = (startAngle_0 + endAngle_0) / 2.0f;
    float half_0 = (endAngle_0 - startAngle_0) / 2.0f;

    float cosMid_0 = cos(mid_0);
    float sinMid_0 = sin(mid_0);
    float _S2 = p_0.x;

#line 146
    float _S3 = p_0.y;

#line 146
    float qx_0 = cosMid_0 * _S2 + sinMid_0 * _S3;
    float qy_0 = abs(- sinMid_0 * _S2 + cosMid_0 * _S3);
    float r_0 = sqrt(qx_0 * qx_0 + qy_0 * qy_0);

    float sinHalf_0 = sin(half_0);
    float cosHalf_0 = cos(half_0);
    float w_0 = qx_0 * sinHalf_0 - qy_0 * cosHalf_0;

#line 152
    float d_0;


    if(w_0 >= rounding_0)
    {

#line 155
        d_0 = max(max(rIn_0 - r_0, r_0 - rOut_0), rounding_0 - w_0);

#line 155
    }
    else
    {

#line 162
        float _S4 = rounding_0 * rounding_0;

#line 161
        float s_0 = clamp(qx_0 * cosHalf_0 + qy_0 * sinHalf_0, sqrt(max(rIn_0 * rIn_0 - _S4, 0.0f)), sqrt(max(rOut_0 * rOut_0 - _S4, 0.0f)));

#line 166
        float dx_0 = qx_0 - (s_0 * cosHalf_0 + rounding_0 * sinHalf_0);
        float dy_0 = qy_0 - (s_0 * sinHalf_0 - rounding_0 * cosHalf_0);

#line 167
        d_0 = sqrt(dx_0 * dx_0 + dy_0 * dy_0);

#line 155
    }

#line 170
    return d_0 - rounding_0;
}


#line 120
float sdRoundedRect_0(float2 p_1, float2 halfSize_0, float4 radii_1)
{

#line 120
    float r_1;


    if((p_1.x) >= 0.0f)
    {

#line 123
        if((p_1.y) >= 0.0f)
        {

#line 123
            r_1 = radii_1.z;

#line 123
        }
        else
        {

#line 123
            r_1 = radii_1.y;

#line 123
        }

#line 123
    }
    else
    {

#line 124
        if((p_1.y) >= 0.0f)
        {

#line 124
            r_1 = radii_1.w;

#line 124
        }
        else
        {

#line 124
            r_1 = radii_1.x;

#line 124
        }

#line 123
    }

    float2 q_0 = abs(p_1) - (halfSize_0 - float2(r_1) );


    return length(max(q_0, float2(0.0f) )) + min(max(q_0.x, q_0.y), 0.0f) - r_1;
}


#line 87
float stopValue_0(int index_0, int block_0, KernelContext_0 thread* kernelContext_1)
{
    int width_0 = int(kernelContext_1->u_0->colorA_0.x);
    int _S5 = index_0 % width_0;

#line 90
    int _S6 = block_0 * int(kernelContext_1->u_0->colorA_0.y);

#line 90
    int _S7 = index_0 / width_0;

#line 90
    int3 _S8 = int3(_S5, _S6 + _S7, int(0));

#line 90
    return ((kernelContext_1->colorTexture_0).read(vec<uint,2>(((_S8)).xy), uint(((_S8)).z))).x;
}


#line 87
float stopValue_1(int index_1, int block_1, KernelContext_0 thread* kernelContext_2)
{
    int width_1 = int(kernelContext_2->u_0->colorA_0.x);
    int _S9 = index_1 % width_1;

#line 90
    int _S10 = block_1 * int(kernelContext_2->u_0->colorA_0.y);

#line 90
    int _S11 = index_1 / width_1;

#line 90
    int3 _S12 = int3(_S9, _S10 + _S11, int(0));

#line 90
    return ((kernelContext_2->colorTexture_0).read(vec<uint,2>(((_S12)).xy), uint(((_S12)).z))).x;
}

float4 stopColor_0(int index_2, KernelContext_0 thread* kernelContext_3)
{

#line 93
    float _S13 = stopValue_1(index_2, int(1), kernelContext_3);

#line 93
    float _S14 = stopValue_1(index_2, int(2), kernelContext_3);

#line 93
    float _S15 = stopValue_1(index_2, int(3), kernelContext_3);

#line 93
    float _S16 = stopValue_1(index_2, int(4), kernelContext_3);

    return float4(_S13, _S14, _S15, _S16);
}


#line 77
float4 gradientColor_0(float4 from_0, float4 to_0, float t_0, float premultiplied_0)
{
    if(premultiplied_0 < 0.5f)
    {

#line 79
        return mix(from_0, to_0, float4(t_0) );
    }

#line 80
    float _S17 = from_0.w;

#line 80
    float _S18 = to_0.w;

#line 80
    float4 mixed_0 = mix(float4(from_0.xyz * float3(_S17) , _S17), float4(to_0.xyz * float3(_S18) , _S18), float4(t_0) );
    float _S19 = mixed_0.w;

#line 81
    float4 _S20;

#line 81
    if(_S19 > 0.0f)
    {

#line 81
        _S20 = float4(mixed_0.xyz / float3(_S19) , _S19);

#line 81
    }
    else
    {

#line 81
        _S20 = float4(0.0f, 0.0f, 0.0f, 0.0f);

#line 81
    }

#line 81
    return _S20;
}


#line 100
float4 tableColor_0(float t_1, KernelContext_0 thread* kernelContext_4)
{
    int count_0 = int(kernelContext_4->u_0->colorA_0.z);
    if(t_1 != t_1)
    {

#line 103
        float4 _S21 = stopColor_0(count_0 - int(1), kernelContext_4);

#line 103
        return _S21;
    }

#line 103
    int low_0 = int(0);

#line 103
    int high_0 = count_0;


    for(;;)
    {

#line 106
        if(low_0 < high_0)
        {
        }
        else
        {

#line 106
            break;
        }
        int middle_0 = (low_0 + high_0) / int(2);

#line 108
        float _S22 = stopValue_0(middle_0, int(0), kernelContext_4);
        if(_S22 <= t_1)
        {

#line 109
            low_0 = middle_0 + int(1);

#line 109
        }
        else
        {

#line 109
            high_0 = middle_0;

#line 109
        }

#line 106
    }

#line 111
    int at_0 = low_0 - int(1);
    if(at_0 < int(0))
    {

#line 112
        float4 _S23 = stopColor_0(int(0), kernelContext_4);

#line 112
        return _S23;
    }

#line 113
    int _S24 = count_0 - int(1);

#line 113
    if(at_0 == _S24)
    {

#line 113
        float4 _S25 = stopColor_0(_S24, kernelContext_4);

#line 113
        return _S25;
    }

#line 113
    float _S26 = stopValue_0(at_0, int(0), kernelContext_4);

    int _S27 = at_0 + int(1);

#line 115
    float _S28 = stopValue_0(_S27, int(0), kernelContext_4);

#line 115
    float4 _S29 = stopColor_0(at_0, kernelContext_4);

#line 115
    float4 _S30 = stopColor_0(_S27, kernelContext_4);
    return gradientColor_0(_S29, _S30, clamp((t_1 - _S26) / (_S28 - _S26), 0.0f, 1.0f), kernelContext_4->u_0->flags_0.w);
}


#line 116
struct pixelOutput_0
{
    float4 output_1 [[color(0)]];
};


#line 182
[[fragment]] pixelOutput_0 sdf_fragment(float4 position_0 [[position]], DrawUniforms_0 constant* u_2 [[buffer(0)]], texture2d<float, access::sample> colorTexture_2 [[texture(1)]], texture2d<float, access::sample> coverageTexture_2 [[texture(0)]], sampler textureSampler_2 [[sampler(0)]])
{

#line 182
    thread KernelContext_0 kernelContext_5;

#line 182
    (&kernelContext_5)->u_0 = u_2;

#line 182
    (&kernelContext_5)->colorTexture_0 = colorTexture_2;

#line 182
    (&kernelContext_5)->coverageTexture_0 = coverageTexture_2;

#line 182
    (&kernelContext_5)->textureSampler_0 = textureSampler_2;


    float2 pixel_0 = position_0.xy;

    float _S31 = pixel_0.x;

#line 187
    float _S32 = pixel_0.y;

#line 187
    float _S33 = _S31 * u_2->inv0_0.x + _S32 * u_2->inv0_0.y + u_2->inv0_0.z;
    float _S34 = _S31 * u_2->inv1_0.x + _S32 * u_2->inv1_0.y + u_2->inv1_0.z;

#line 186
    float2 local_0 = float2(_S33, _S34);

#line 186
    bool _S35;

#line 192
    if((u_2->flags_0.x) > 2.5f)
    {

#line 192
        _S35 = (u_2->flags_0.x) < 3.5f;

#line 192
    }
    else
    {

#line 192
        _S35 = false;

#line 192
    }

#line 192
    float d_1;

#line 192
    if(_S35)
    {

#line 192
        d_1 = sdAnnularSector_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->radii_0.x, (&kernelContext_5)->u_0->rect_0.z, (&kernelContext_5)->u_0->radii_0.y, (&kernelContext_5)->u_0->radii_0.z, (&kernelContext_5)->u_0->radii_0.w);

#line 192
    }
    else
    {



        float d_2 = sdRoundedRect_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->rect_0.zw, (&kernelContext_5)->u_0->radii_0);
        if((u_2->flags_0.x) > 0.5f)
        {

#line 199
            _S35 = (u_2->flags_0.x) < 1.5f;

#line 199
        }
        else
        {

#line 199
            _S35 = false;

#line 199
        }

#line 199
        if(_S35)
        {

#line 199
            d_1 = abs(d_2) - u_2->inv1_0.w / 2.0f;

#line 199
        }
        else
        {

#line 199
            d_1 = d_2;

#line 199
        }

#line 192
    }

#line 204
    if((u_2->flags_0.x) > 1.5f)
    {

#line 204
        _S35 = (u_2->flags_0.x) < 2.5f;

#line 204
    }
    else
    {

#line 204
        _S35 = false;

#line 204
    }

#line 204
    float coverage_0;

#line 204
    if(_S35)
    {

        float sigma_0 = u_2->inv1_0.w * u_2->inv0_0.w / 2.0f;
        if(sigma_0 <= 0.0f)
        {

#line 208
            coverage_0 = clamp(0.5f - d_1 * u_2->inv0_0.w, 0.0f, 1.0f);

#line 208
        }
        else
        {



            float t_2 = clamp((d_1 * u_2->inv0_0.w + 1.5f * sigma_0) / (3.0f * sigma_0), 0.0f, 1.0f);

#line 214
            coverage_0 = 1.0f - t_2 * t_2 * (3.0f - 2.0f * t_2);

#line 208
        }

#line 204
    }
    else
    {

#line 204
        coverage_0 = clamp(0.5f - d_1 * u_2->inv0_0.w, 0.0f, 1.0f);

#line 204
    }

#line 222
    if(coverage_0 <= 0.0f)
    {

#line 222
        discard_fragment();

#line 222
    }



    if((u_2->flags_0.z) > 0.5f)
    {

        float coverage_1 = coverage_0 * clamp(0.5f - sdRoundedRect_0(pixel_0 - (&kernelContext_5)->u_0->clipRect_0.xy, (&kernelContext_5)->u_0->clipRect_0.zw, (&kernelContext_5)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_1 <= 0.0f)
        {

#line 230
            discard_fragment();

#line 230
        }

#line 230
        coverage_0 = coverage_1;

#line 226
    }

#line 236
    float4 _S36 = (&kernelContext_5)->u_0->colorA_0;

#line 236
    float dx_1;

#line 236
    float dy_1;

#line 236
    float4 srgb_0;
    if((u_2->flags_0.y) > 3.5f)
    {
        if(((&kernelContext_5)->u_0->gradient_0.z) <= 0.0f)
        {

#line 239
            dx_1 = 0.0f;

#line 239
        }
        else
        {

#line 239
            dx_1 = (_S33 - (&kernelContext_5)->u_0->gradient_0.x) / (&kernelContext_5)->u_0->gradient_0.z;

#line 239
        }
        if(((&kernelContext_5)->u_0->gradient_0.w) <= 0.0f)
        {

#line 240
            dy_1 = 0.0f;

#line 240
        }
        else
        {

#line 240
            dy_1 = (_S34 - (&kernelContext_5)->u_0->gradient_0.y) / (&kernelContext_5)->u_0->gradient_0.w;

#line 240
        }

#line 240
        float4 _S37 = tableColor_0(sqrt(dx_1 * dx_1 + dy_1 * dy_1), &kernelContext_5);

#line 240
        srgb_0 = _S37;

#line 237
    }
    else
    {



        if((u_2->flags_0.y) > 2.5f)
        {
            float2 axis_0 = (&kernelContext_5)->u_0->gradient_0.zw - (&kernelContext_5)->u_0->gradient_0.xy;
            float len2_0 = dot(axis_0, axis_0);
            if(len2_0 <= 0.0f)
            {

#line 247
                d_1 = 0.0f;

#line 247
            }
            else
            {

#line 247
                d_1 = dot(local_0 - (&kernelContext_5)->u_0->gradient_0.xy, axis_0) / len2_0;

#line 247
            }

#line 247
            float4 _S38 = tableColor_0(d_1, &kernelContext_5);

#line 247
            srgb_0 = _S38;

#line 243
        }
        else
        {



            if((u_2->flags_0.y) > 1.5f)
            {

                if(((&kernelContext_5)->u_0->gradient_0.z) <= 0.0f)
                {

#line 252
                    dx_1 = 0.0f;

#line 252
                }
                else
                {

#line 252
                    dx_1 = (_S33 - (&kernelContext_5)->u_0->gradient_0.x) / (&kernelContext_5)->u_0->gradient_0.z;

#line 252
                }
                if(((&kernelContext_5)->u_0->gradient_0.w) <= 0.0f)
                {

#line 253
                    dy_1 = 0.0f;

#line 253
                }
                else
                {

#line 253
                    dy_1 = (_S34 - (&kernelContext_5)->u_0->gradient_0.y) / (&kernelContext_5)->u_0->gradient_0.w;

#line 253
                }

#line 253
                srgb_0 = gradientColor_0((&kernelContext_5)->u_0->colorA_0, (&kernelContext_5)->u_0->colorB_0, clamp(sqrt(dx_1 * dx_1 + dy_1 * dy_1), 0.0f, 1.0f), u_2->flags_0.w);

#line 249
            }
            else
            {

#line 257
                if((u_2->flags_0.y) > 0.5f)
                {
                    float2 axis_1 = (&kernelContext_5)->u_0->gradient_0.zw - (&kernelContext_5)->u_0->gradient_0.xy;
                    float len2_1 = dot(axis_1, axis_1);
                    if(len2_1 <= 0.0f)
                    {

#line 261
                        dx_1 = 0.0f;

#line 261
                    }
                    else
                    {

#line 261
                        dx_1 = clamp(dot(local_0 - (&kernelContext_5)->u_0->gradient_0.xy, axis_1) / len2_1, 0.0f, 1.0f);

#line 261
                    }

#line 261
                    srgb_0 = gradientColor_0((&kernelContext_5)->u_0->colorA_0, (&kernelContext_5)->u_0->colorB_0, dx_1, u_2->flags_0.w);

#line 257
                }
                else
                {

#line 257
                    srgb_0 = _S36;

#line 257
                }

#line 249
            }

#line 243
        }

#line 237
    }

#line 267
    float a_0 = srgb_0.w * coverage_0;

#line 267
    pixelOutput_0 _S39 = { float4(srgb_0.xyz * float3(a_0) , a_0) };
    return _S39;
}


#line 53
float srgbToLinear_0(float c_0)
{
    float _S40 = clamp(c_0, 0.0f, 1.0f);

#line 55
    float _S41;
    if(_S40 <= 0.04044999927282333f)
    {

#line 56
        _S41 = _S40 / 12.92000007629394531f;

#line 56
    }
    else
    {

#line 56
        _S41 = pow((_S40 + 0.05499999970197678f) / 1.0549999475479126f, 2.40000009536743164f);

#line 56
    }

#line 56
    return _S41;
}


#line 41
float linearToSrgb_0(float c_1)
{
    float _S42 = clamp(c_1, 0.0f, 1.0f);

#line 43
    float _S43;
    if(_S42 <= 0.00313080009073019f)
    {

#line 44
        _S43 = _S42 * 12.92000007629394531f;

#line 44
    }
    else
    {

#line 44
        _S43 = 1.0549999475479126f * pow(_S42, 0.4166666567325592f) - 0.05499999970197678f;

#line 44
    }

#line 44
    return _S43;
}


#line 64
float glyphCoverage_0(float coverage_2, float3 srgb_1)
{
    float src_0 = linearToSrgb_0(srgbToLinear_0(srgb_1.x) * 0.2125999927520752f + srgbToLinear_0(srgb_1.y) * 0.71520000696182251f + srgbToLinear_0(srgb_1.z) * 0.07220000028610229f);

    float dst_0 = 1.0f - src_0;
    float _S44 = src_0 - dst_0;

#line 69
    if((abs(_S44)) < 0.00390625f)
    {

#line 69
        return coverage_2;
    }
    return clamp((linearToSrgb_0(srgbToLinear_0(src_0) * coverage_2 + srgbToLinear_0(dst_0) * (1.0f - coverage_2)) - dst_0) / _S44, 0.0f, 1.0f);
}


#line 71
struct pixelOutput_1
{
    float4 output_2 [[color(0)]];
};


#line 275
[[fragment]] pixelOutput_1 textured_fragment(float4 position_1 [[position]], DrawUniforms_0 constant* u_3 [[buffer(0)]], texture2d<float, access::sample> colorTexture_3 [[texture(1)]], texture2d<float, access::sample> coverageTexture_3 [[texture(0)]], sampler textureSampler_3 [[sampler(0)]])
{

#line 275
    thread KernelContext_0 kernelContext_6;

#line 275
    (&kernelContext_6)->u_0 = u_3;

#line 275
    (&kernelContext_6)->colorTexture_0 = colorTexture_3;

#line 275
    (&kernelContext_6)->coverageTexture_0 = coverageTexture_3;

#line 275
    (&kernelContext_6)->textureSampler_0 = textureSampler_3;

    float2 pixel_1 = position_1.xy;

    float _S45 = pixel_1.x;

#line 279
    float _S46 = pixel_1.y;

#line 279
    float _S47 = _S45 * u_3->inv0_0.x + _S46 * u_3->inv0_0.y + u_3->inv0_0.z;
    float _S48 = _S45 * u_3->inv1_0.x + _S46 * u_3->inv1_0.y + u_3->inv1_0.z;

#line 278
    float2 local_1 = float2(_S47, _S48);

#line 284
    float2 uv_0 = (local_1 - (u_3->rect_0.xy - u_3->rect_0.zw)) / (u_3->rect_0.zw * float2(2.0f) );
    float _S49 = uv_0.x;

#line 285
    bool _S50;

#line 285
    if(_S49 < 0.0f)
    {

#line 285
        _S50 = true;

#line 285
    }
    else
    {

#line 285
        _S50 = _S49 >= 1.0f;

#line 285
    }

#line 285
    if(_S50)
    {

#line 285
        _S50 = true;

#line 285
    }
    else
    {

#line 285
        _S50 = (uv_0.y) < 0.0f;

#line 285
    }

#line 285
    if(_S50)
    {

#line 285
        _S50 = true;

#line 285
    }
    else
    {

#line 285
        _S50 = (uv_0.y) >= 1.0f;

#line 285
    }

#line 285
    if(_S50)
    {

#line 285
        discard_fragment();

#line 285
    }



    int3 _S51 = int3(min(int((&kernelContext_6)->u_0->gradient_0.x) - int(1), int(_S49 * (&kernelContext_6)->u_0->gradient_0.x)), min(int((&kernelContext_6)->u_0->gradient_0.y) - int(1), int(uv_0.y * (&kernelContext_6)->u_0->gradient_0.y)), int(0));

#line 289
    float coverage_3 = (((&kernelContext_6)->coverageTexture_0).read(vec<uint,2>(((_S51)).xy), uint(((_S51)).z)).x);
    if(coverage_3 <= 0.0f)
    {

#line 290
        discard_fragment();

#line 290
    }

#line 297
    float4 _S52 = (&kernelContext_6)->u_0->colorA_0;

#line 297
    float coverage_4;

#line 297
    float dy_2;

#line 297
    float4 srgb_2;
    if(((&kernelContext_6)->u_0->flags_0.y) > 3.5f)
    {
        if(((&kernelContext_6)->u_0->radii_0.z) <= 0.0f)
        {

#line 300
            coverage_4 = 0.0f;

#line 300
        }
        else
        {

#line 300
            coverage_4 = (_S47 - (&kernelContext_6)->u_0->radii_0.x) / (&kernelContext_6)->u_0->radii_0.z;

#line 300
        }
        if(((&kernelContext_6)->u_0->radii_0.w) <= 0.0f)
        {

#line 301
            dy_2 = 0.0f;

#line 301
        }
        else
        {

#line 301
            dy_2 = (_S48 - (&kernelContext_6)->u_0->radii_0.y) / (&kernelContext_6)->u_0->radii_0.w;

#line 301
        }

#line 301
        float4 _S53 = tableColor_0(sqrt(coverage_4 * coverage_4 + dy_2 * dy_2), &kernelContext_6);

#line 301
        srgb_2 = _S53;

#line 298
    }
    else
    {



        if(((&kernelContext_6)->u_0->flags_0.y) > 2.5f)
        {
            float2 axis_2 = (&kernelContext_6)->u_0->radii_0.zw - (&kernelContext_6)->u_0->radii_0.xy;
            float len2_2 = dot(axis_2, axis_2);
            if(len2_2 <= 0.0f)
            {

#line 308
                coverage_4 = 0.0f;

#line 308
            }
            else
            {

#line 308
                coverage_4 = dot(local_1 - (&kernelContext_6)->u_0->radii_0.xy, axis_2) / len2_2;

#line 308
            }

#line 308
            float4 _S54 = tableColor_0(coverage_4, &kernelContext_6);

#line 308
            srgb_2 = _S54;

#line 304
        }
        else
        {



            if(((&kernelContext_6)->u_0->flags_0.y) > 1.5f)
            {

                if(((&kernelContext_6)->u_0->radii_0.z) <= 0.0f)
                {

#line 313
                    coverage_4 = 0.0f;

#line 313
                }
                else
                {

#line 313
                    coverage_4 = (_S47 - (&kernelContext_6)->u_0->radii_0.x) / (&kernelContext_6)->u_0->radii_0.z;

#line 313
                }
                if(((&kernelContext_6)->u_0->radii_0.w) <= 0.0f)
                {

#line 314
                    dy_2 = 0.0f;

#line 314
                }
                else
                {

#line 314
                    dy_2 = (_S48 - (&kernelContext_6)->u_0->radii_0.y) / (&kernelContext_6)->u_0->radii_0.w;

#line 314
                }

#line 314
                srgb_2 = gradientColor_0((&kernelContext_6)->u_0->colorA_0, (&kernelContext_6)->u_0->colorB_0, clamp(sqrt(coverage_4 * coverage_4 + dy_2 * dy_2), 0.0f, 1.0f), (&kernelContext_6)->u_0->flags_0.w);

#line 310
            }
            else
            {

#line 318
                if(((&kernelContext_6)->u_0->flags_0.y) > 0.5f)
                {
                    float2 axis_3 = (&kernelContext_6)->u_0->radii_0.zw - (&kernelContext_6)->u_0->radii_0.xy;
                    float len2_3 = dot(axis_3, axis_3);
                    if(len2_3 <= 0.0f)
                    {

#line 322
                        coverage_4 = 0.0f;

#line 322
                    }
                    else
                    {

#line 322
                        coverage_4 = clamp(dot(local_1 - (&kernelContext_6)->u_0->radii_0.xy, axis_3) / len2_3, 0.0f, 1.0f);

#line 322
                    }

#line 322
                    srgb_2 = gradientColor_0((&kernelContext_6)->u_0->colorA_0, (&kernelContext_6)->u_0->colorB_0, coverage_4, (&kernelContext_6)->u_0->flags_0.w);

#line 318
                }
                else
                {

#line 318
                    srgb_2 = _S52;

#line 318
                }

#line 310
            }

#line 304
        }

#line 298
    }

#line 328
    if(((&kernelContext_6)->u_0->flags_0.x) > 0.5f)
    {

#line 328
        coverage_4 = glyphCoverage_0(coverage_3, srgb_2.xyz);

#line 328
    }
    else
    {

#line 328
        coverage_4 = coverage_3;

#line 328
    }

    if(((&kernelContext_6)->u_0->flags_0.z) > 0.5f)
    {

        float coverage_5 = coverage_4 * clamp(0.5f - sdRoundedRect_0(pixel_1 - (&kernelContext_6)->u_0->clipRect_0.xy, (&kernelContext_6)->u_0->clipRect_0.zw, (&kernelContext_6)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_5 <= 0.0f)
        {

#line 334
            discard_fragment();

#line 334
        }

#line 334
        coverage_4 = coverage_5;

#line 330
    }

#line 337
    float a_1 = srgb_2.w * coverage_4;

#line 337
    pixelOutput_1 _S55 = { float4(srgb_2.xyz * float3(a_1) , a_1) };
    return _S55;
}


#line 338
struct pixelOutput_2
{
    float4 output_3 [[color(0)]];
};


#line 348
[[fragment]] pixelOutput_2 blur_down(float4 position_2 [[position]], DrawUniforms_0 constant* u_4 [[buffer(0)]], texture2d<float, access::sample> colorTexture_4 [[texture(1)]], texture2d<float, access::sample> coverageTexture_4 [[texture(0)]], sampler textureSampler_4 [[sampler(0)]])
{

#line 348
    thread KernelContext_0 kernelContext_7;

#line 348
    (&kernelContext_7)->u_0 = u_4;

#line 348
    (&kernelContext_7)->colorTexture_0 = colorTexture_4;

#line 348
    (&kernelContext_7)->coverageTexture_0 = coverageTexture_4;

#line 348
    (&kernelContext_7)->textureSampler_0 = textureSampler_4;

    float2 uv_1 = position_2.xy / (u_4->rect_0.zw * float2(2.0f) );
    float2 half_1 = u_4->gradient_0.xy;

#line 356
    float2 _S56 = float2(half_1.x, - half_1.y);

#line 356
    pixelOutput_2 _S57 = { (((colorTexture_4).sample((textureSampler_4), (uv_1))) * float4(4.0f)  + ((colorTexture_4).sample((textureSampler_4), (uv_1 - half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + _S56))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 - _S56)))) / float4(8.0f)  };

    return _S57;
}


#line 358
struct pixelOutput_3
{
    float4 output_4 [[color(0)]];
};


#line 362
[[fragment]] pixelOutput_3 blur_up(float4 position_3 [[position]], DrawUniforms_0 constant* u_5 [[buffer(0)]], texture2d<float, access::sample> colorTexture_5 [[texture(1)]], texture2d<float, access::sample> coverageTexture_5 [[texture(0)]], sampler textureSampler_5 [[sampler(0)]])
{

#line 362
    thread KernelContext_0 kernelContext_8;

#line 362
    (&kernelContext_8)->u_0 = u_5;

#line 362
    (&kernelContext_8)->colorTexture_0 = colorTexture_5;

#line 362
    (&kernelContext_8)->coverageTexture_0 = coverageTexture_5;

#line 362
    (&kernelContext_8)->textureSampler_0 = textureSampler_5;

    float2 uv_2 = position_3.xy / (u_5->rect_0.zw * float2(2.0f) );
    float2 half_2 = u_5->gradient_0.xy;

    float _S58 = half_2.x;

#line 367
    float _S59 = - _S58;
    float _S60 = half_2.y;

#line 368
    float4 _S61 = float4(2.0f) ;



    float _S62 = - _S60;

#line 372
    pixelOutput_3 _S63 = { (((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S59 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S59, _S60)))) * _S61 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S60 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S58, _S60)))) * _S61 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S58 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S58, _S62)))) * _S61 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S62 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S59, _S62)))) * _S61) / float4(12.0f)  };


    return _S63;
}


#line 375
struct pixelOutput_4
{
    float4 output_5 [[color(0)]];
};


#line 385
[[fragment]] pixelOutput_4 layer_composite(float4 position_4 [[position]], DrawUniforms_0 constant* u_6 [[buffer(0)]], texture2d<float, access::sample> colorTexture_6 [[texture(1)]], texture2d<float, access::sample> coverageTexture_6 [[texture(0)]], sampler textureSampler_6 [[sampler(0)]])
{

#line 385
    thread KernelContext_0 kernelContext_9;

#line 385
    (&kernelContext_9)->u_0 = u_6;

#line 385
    (&kernelContext_9)->colorTexture_0 = colorTexture_6;

#line 385
    (&kernelContext_9)->coverageTexture_0 = coverageTexture_6;

#line 385
    (&kernelContext_9)->textureSampler_0 = textureSampler_6;

    float2 pixel_2 = position_4.xy;

    float _S64 = pixel_2.x;

#line 389
    float _S65 = pixel_2.y;



    float2 uv_3 = (float2(_S64 * u_6->inv0_0.x + _S65 * u_6->inv0_0.y + u_6->inv0_0.z, _S64 * u_6->inv1_0.x + _S65 * u_6->inv1_0.y + u_6->inv1_0.z) - (u_6->rect_0.xy - u_6->rect_0.zw)) / (u_6->rect_0.zw * float2(2.0f) );
    float _S66 = uv_3.x;

#line 394
    bool _S67;

#line 394
    if(_S66 < 0.0f)
    {

#line 394
        _S67 = true;

#line 394
    }
    else
    {

#line 394
        _S67 = _S66 >= 1.0f;

#line 394
    }

#line 394
    if(_S67)
    {

#line 394
        _S67 = true;

#line 394
    }
    else
    {

#line 394
        _S67 = (uv_3.y) < 0.0f;

#line 394
    }

#line 394
    if(_S67)
    {

#line 394
        _S67 = true;

#line 394
    }
    else
    {

#line 394
        _S67 = (uv_3.y) >= 1.0f;

#line 394
    }

#line 394
    if(_S67)
    {

#line 394
        discard_fragment();

#line 394
    }



    int3 _S68 = int3(min(int((&kernelContext_9)->u_0->gradient_0.x) - int(1), int(_S66 * (&kernelContext_9)->u_0->gradient_0.x)), min(int((&kernelContext_9)->u_0->gradient_0.y) - int(1), int(uv_3.y * (&kernelContext_9)->u_0->gradient_0.y)), int(0));

#line 398
    float4 texel_0 = (((&kernelContext_9)->colorTexture_0).read(vec<uint,2>(((_S68)).xy), uint(((_S68)).z)));

    float alpha_0 = (&kernelContext_9)->u_0->colorA_0.w;

#line 400
    float alpha_1;
    if(((&kernelContext_9)->u_0->flags_0.z) > 0.5f)
    {

#line 401
        alpha_1 = alpha_0 * clamp(0.5f - sdRoundedRect_0(pixel_2 - (&kernelContext_9)->u_0->clipRect_0.xy, (&kernelContext_9)->u_0->clipRect_0.zw, (&kernelContext_9)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 401
    }
    else
    {

#line 401
        alpha_1 = alpha_0;

#line 401
    }

#line 406
    if(alpha_1 <= 0.0f)
    {

#line 406
        discard_fragment();

#line 406
    }

#line 406
    pixelOutput_4 _S69 = { texel_0 * float4(alpha_1)  };

    return _S69;
}


#line 47
float3 linearToSrgb3_0(float3 c_2)
{
    return float3(linearToSrgb_0(c_2.x), linearToSrgb_0(c_2.y), linearToSrgb_0(c_2.z));
}


#line 49
struct pixelOutput_5
{
    float4 output_6 [[color(0)]];
};


#line 416
[[fragment]] pixelOutput_5 textured_rgba_fragment(float4 position_5 [[position]], DrawUniforms_0 constant* u_7 [[buffer(0)]], texture2d<float, access::sample> colorTexture_7 [[texture(1)]], texture2d<float, access::sample> coverageTexture_7 [[texture(0)]], sampler textureSampler_7 [[sampler(0)]])
{

#line 416
    thread KernelContext_0 kernelContext_10;

#line 416
    (&kernelContext_10)->u_0 = u_7;

#line 416
    (&kernelContext_10)->colorTexture_0 = colorTexture_7;

#line 416
    (&kernelContext_10)->coverageTexture_0 = coverageTexture_7;

#line 416
    (&kernelContext_10)->textureSampler_0 = textureSampler_7;

    float2 pixel_3 = position_5.xy;

    float _S70 = pixel_3.x;

#line 420
    float _S71 = pixel_3.y;



    float2 uv_4 = (float2(_S70 * u_7->inv0_0.x + _S71 * u_7->inv0_0.y + u_7->inv0_0.z, _S70 * u_7->inv1_0.x + _S71 * u_7->inv1_0.y + u_7->inv1_0.z) - (u_7->rect_0.xy - u_7->rect_0.zw)) / (u_7->rect_0.zw * float2(2.0f) );
    float _S72 = uv_4.x;

#line 425
    bool _S73;

#line 425
    if(_S72 < 0.0f)
    {

#line 425
        _S73 = true;

#line 425
    }
    else
    {

#line 425
        _S73 = _S72 >= 1.0f;

#line 425
    }

#line 425
    if(_S73)
    {

#line 425
        _S73 = true;

#line 425
    }
    else
    {

#line 425
        _S73 = (uv_4.y) < 0.0f;

#line 425
    }

#line 425
    if(_S73)
    {

#line 425
        _S73 = true;

#line 425
    }
    else
    {

#line 425
        _S73 = (uv_4.y) >= 1.0f;

#line 425
    }

#line 425
    if(_S73)
    {

#line 425
        discard_fragment();

#line 425
    }



    int3 _S74 = int3(min(int((&kernelContext_10)->u_0->gradient_0.x) - int(1), int(_S72 * (&kernelContext_10)->u_0->gradient_0.x)), min(int((&kernelContext_10)->u_0->gradient_0.y) - int(1), int(uv_4.y * (&kernelContext_10)->u_0->gradient_0.y)), int(0));

#line 429
    float4 texel_1 = (((&kernelContext_10)->colorTexture_0).read(vec<uint,2>(((_S74)).xy), uint(((_S74)).z)));

#line 429
    float coverage_6;


    if(((&kernelContext_10)->u_0->flags_0.z) > 0.5f)
    {

#line 432
        coverage_6 = clamp(0.5f - sdRoundedRect_0(pixel_3 - (&kernelContext_10)->u_0->clipRect_0.xy, (&kernelContext_10)->u_0->clipRect_0.zw, (&kernelContext_10)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 432
    }
    else
    {

#line 432
        coverage_6 = 1.0f;

#line 432
    }

#line 438
    float a_2 = texel_1.w * coverage_6;
    if(a_2 <= 0.0f)
    {

#line 439
        discard_fragment();

#line 439
    }

#line 439
    pixelOutput_5 _S75 = { float4(linearToSrgb3_0(texel_1.xyz) * float3(a_2) , a_2) };
    return _S75;
}


#line 447
float tileTexel_0(float offset_0, float period_0, float extent_0, float repeats_0, float size_0)
{

#line 447
    bool _S76;

    if(!(period_0 > 0.0f))
    {

#line 449
        _S76 = true;

#line 449
    }
    else
    {

#line 449
        _S76 = !(extent_0 > 0.0f);

#line 449
    }

#line 449
    if(_S76)
    {

#line 449
        _S76 = true;

#line 449
    }
    else
    {

#line 449
        _S76 = size_0 <= 0.0f;

#line 449
    }

#line 449
    if(_S76)
    {

#line 449
        return -1.0f;
    }

#line 450
    float cell_0 = floor(offset_0 / period_0);
    float within_0 = offset_0 - cell_0 * period_0;

#line 451
    float cell_1;

#line 451
    float within_1;


    if(within_0 < 0.0f)
    {

#line 454
        float within_2 = within_0 + period_0;

#line 454
        cell_1 = cell_0 - 1.0f;

#line 454
        within_1 = within_2;

#line 454
    }
    else
    {

#line 455
        if(within_0 >= period_0)
        {

#line 455
            float within_3 = within_0 - period_0;

#line 455
            cell_1 = cell_0 + 1.0f;

#line 455
            within_1 = within_3;

#line 455
        }
        else
        {

#line 455
            cell_1 = cell_0;

#line 455
            within_1 = within_0;

#line 455
        }

#line 454
    }

    if(repeats_0 < 0.5f)
    {

#line 456
        _S76 = cell_1 != 0.0f;

#line 456
    }
    else
    {

#line 456
        _S76 = false;

#line 456
    }

#line 456
    if(_S76)
    {

#line 456
        return -1.0f;
    }

#line 457
    if(within_1 >= extent_0)
    {

#line 457
        _S76 = extent_0 < period_0;

#line 457
    }
    else
    {

#line 457
        _S76 = false;

#line 457
    }

#line 457
    if(_S76)
    {

#line 457
        return -1.0f;
    }

#line 458
    return min(within_1 / extent_0, 1.0f) * size_0;
}


#line 467
int tileIndex_0(int index_3, int size_1, float wraps_0)
{
    if(wraps_0 < 0.5f)
    {

#line 469
        return clamp(index_3, int(0), size_1 - int(1));
    }

#line 469
    int _S77;
    if(index_3 < int(0))
    {

#line 470
        int _S78 = size_1 - int(1);

#line 470
        int _S79 = (int(-1) - index_3) % size_1;

#line 470
        _S77 = _S78 - _S79;

#line 470
    }
    else
    {

#line 470
        int _S80 = index_3 % size_1;

#line 470
        _S77 = _S80;

#line 470
    }

#line 470
    return _S77;
}


float4 tileTexelPremultiplied_0(int x_0, int y_0, KernelContext_0 thread* kernelContext_11)
{
    int3 _S81 = int3(x_0, y_0, int(0));

#line 476
    float4 texel_2 = ((kernelContext_11->colorTexture_0).read(vec<uint,2>(((_S81)).xy), uint(((_S81)).z)));
    float _S82 = texel_2.w;

#line 477
    return float4(texel_2.xyz * float3(_S82) , _S82);
}


#line 477
struct pixelOutput_6
{
    float4 output_7 [[color(0)]];
};


#line 489
[[fragment]] pixelOutput_6 tiled_rgba_fragment(float4 position_6 [[position]], DrawUniforms_0 constant* u_8 [[buffer(0)]], texture2d<float, access::sample> colorTexture_8 [[texture(1)]], texture2d<float, access::sample> coverageTexture_8 [[texture(0)]], sampler textureSampler_8 [[sampler(0)]])
{

#line 489
    thread KernelContext_0 kernelContext_12;

#line 489
    (&kernelContext_12)->u_0 = u_8;

#line 489
    (&kernelContext_12)->colorTexture_0 = colorTexture_8;

#line 489
    (&kernelContext_12)->coverageTexture_0 = coverageTexture_8;

#line 489
    (&kernelContext_12)->textureSampler_0 = textureSampler_8;

    float2 pixel_4 = position_6.xy;

    float _S83 = pixel_4.x;

#line 493
    float _S84 = pixel_4.y;

#line 493
    float _S85 = _S83 * u_8->inv0_0.x + _S84 * u_8->inv0_0.y + u_8->inv0_0.z;
    float _S86 = _S83 * u_8->inv1_0.x + _S84 * u_8->inv1_0.y + u_8->inv1_0.z;



    float2 inside_0 = (float2(_S85, _S86) - (u_8->rect_0.xy - u_8->rect_0.zw)) / (u_8->rect_0.zw * float2(2.0f) );
    float _S87 = inside_0.x;

#line 499
    bool _S88;

#line 499
    if(_S87 < 0.0f)
    {

#line 499
        _S88 = true;

#line 499
    }
    else
    {

#line 499
        _S88 = _S87 >= 1.0f;

#line 499
    }

#line 499
    if(_S88)
    {

#line 499
        _S88 = true;

#line 499
    }
    else
    {

#line 499
        _S88 = (inside_0.y) < 0.0f;

#line 499
    }

#line 499
    if(_S88)
    {

#line 499
        _S88 = true;

#line 499
    }
    else
    {

#line 499
        _S88 = (inside_0.y) >= 1.0f;

#line 499
    }

#line 499
    if(_S88)
    {

#line 499
        discard_fragment();

#line 499
    }

    float x_1 = tileTexel_0(_S85 - (&kernelContext_12)->u_0->radii_0.x, (&kernelContext_12)->u_0->radii_0.z, (&kernelContext_12)->u_0->colorA_0.x, (&kernelContext_12)->u_0->colorB_0.x, (&kernelContext_12)->u_0->gradient_0.x);
    if(x_1 < 0.0f)
    {

#line 502
        discard_fragment();

#line 502
    }
    float y_1 = tileTexel_0(_S86 - (&kernelContext_12)->u_0->radii_0.y, (&kernelContext_12)->u_0->radii_0.w, (&kernelContext_12)->u_0->colorA_0.y, (&kernelContext_12)->u_0->colorB_0.y, (&kernelContext_12)->u_0->gradient_0.y);
    if(y_1 < 0.0f)
    {

#line 504
        discard_fragment();

#line 504
    }

    int width_2 = int((&kernelContext_12)->u_0->gradient_0.x);
    int height_0 = int((&kernelContext_12)->u_0->gradient_0.y);
    float fx_0 = x_1 - 0.5f;
    float fy_0 = y_1 - 0.5f;
    float x0_0 = floor(fx_0);
    float y0_0 = floor(fy_0);
    float ax_0 = fx_0 - x0_0;
    float ay_0 = fy_0 - y0_0;
    int _S89 = int(x0_0);

#line 514
    int left_0 = tileIndex_0(_S89, width_2, (&kernelContext_12)->u_0->colorB_0.z);
    int right_0 = tileIndex_0(_S89 + int(1), width_2, (&kernelContext_12)->u_0->colorB_0.z);
    int _S90 = int(y0_0);

#line 516
    int top_0 = tileIndex_0(_S90, height_0, (&kernelContext_12)->u_0->colorB_0.w);
    int bottom_0 = tileIndex_0(_S90 + int(1), height_0, (&kernelContext_12)->u_0->colorB_0.w);

#line 517
    float4 _S91 = tileTexelPremultiplied_0(left_0, top_0, &kernelContext_12);

#line 517
    float4 _S92 = tileTexelPremultiplied_0(right_0, top_0, &kernelContext_12);
    float4 _S93 = float4(ax_0) ;

#line 518
    float4 above_0 = mix(_S91, _S92, _S93);

#line 518
    float4 _S94 = tileTexelPremultiplied_0(left_0, bottom_0, &kernelContext_12);

#line 518
    float4 _S95 = tileTexelPremultiplied_0(right_0, bottom_0, &kernelContext_12);

    float4 filtered_0 = mix(above_0, mix(_S94, _S95, _S93), float4(ay_0) );

    float coverage_7 = (&kernelContext_12)->u_0->colorA_0.w;

#line 522
    float coverage_8;
    if(((&kernelContext_12)->u_0->flags_0.z) > 0.5f)
    {

#line 523
        coverage_8 = coverage_7 * clamp(0.5f - sdRoundedRect_0(pixel_4 - (&kernelContext_12)->u_0->clipRect_0.xy, (&kernelContext_12)->u_0->clipRect_0.zw, (&kernelContext_12)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 523
    }
    else
    {

#line 523
        coverage_8 = coverage_7;

#line 523
    }

#line 529
    float _S96 = filtered_0.w;

#line 529
    if(_S96 <= 0.0f)
    {

#line 529
        discard_fragment();

#line 529
    }

#line 529
    float3 _S97 = float3(_S96) ;


    float4 result_0 = float4(linearToSrgb3_0(filtered_0.xyz / _S97) * _S97, _S96) * float4(coverage_8) ;
    if((result_0.w) <= 0.0f)
    {

#line 533
        discard_fragment();

#line 533
    }

#line 533
    pixelOutput_6 _S98 = { result_0 };
    return _S98;
}


#line 546
float maskParameter_0(float2 local_2, KernelContext_0 thread* kernelContext_13)
{

#line 546
    float dx_2;

    if((kernelContext_13->u_0->flags_0.y) > 1.5f)
    {
        float2 offset_1 = local_2 - kernelContext_13->u_0->gradient_0.xy;

#line 550
        bool beyond_0;



        if((kernelContext_13->u_0->gradient_0.z) > 0.0f)
        {

#line 554
            float _S99 = clamp(offset_1.x / kernelContext_13->u_0->gradient_0.z, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 554
            beyond_0 = false;

#line 554
            dx_2 = _S99;

#line 554
        }
        else
        {

#line 554
            beyond_0 = (offset_1.x) != 0.0f;

#line 554
            dx_2 = 0.0f;

#line 554
        }

#line 554
        float dy_3;
        if((kernelContext_13->u_0->gradient_0.w) > 0.0f)
        {

#line 555
            dy_3 = clamp(offset_1.y / kernelContext_13->u_0->gradient_0.w, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 555
        }
        else
        {

#line 555
            if((offset_1.y) != 0.0f)
            {

#line 555
                beyond_0 = true;

#line 555
            }

#line 555
            dy_3 = 0.0f;

#line 555
        }
        if(beyond_0)
        {

#line 556
            dx_2 = 9.9999998430674944e+17f;

#line 556
        }
        else
        {

#line 556
            dx_2 = min(sqrt(dx_2 * dx_2 + dy_3 * dy_3), 9.9999998430674944e+17f);

#line 556
        }

#line 556
        return dx_2;
    }
    float2 axis_4 = kernelContext_13->u_0->gradient_0.zw - kernelContext_13->u_0->gradient_0.xy;
    float len2_4 = dot(axis_4, axis_4);
    if(len2_4 <= 0.0f)
    {

#line 560
        dx_2 = 0.0f;

#line 560
    }
    else
    {

#line 560
        dx_2 = clamp(dot(local_2 - kernelContext_13->u_0->gradient_0.xy, axis_4) / len2_4, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 560
    }

#line 560
    return dx_2;
}


#line 571
float maskStopOpacity_0(int index_4, KernelContext_0 thread* kernelContext_14)
{
    int width_3 = int(kernelContext_14->u_0->colorB_0.x);
    int _S100 = index_4 % width_3;

#line 574
    int _S101 = int(kernelContext_14->u_0->colorB_0.y);

#line 574
    int _S102 = index_4 / width_3;

#line 574
    int3 _S103 = int3(_S100, _S101 + _S102, int(0));

#line 574
    return ((kernelContext_14->coverageTexture_0).read(vec<uint,2>(((_S103)).xy), uint(((_S103)).z)).x);
}


#line 565
float maskStopOffset_0(int index_5, KernelContext_0 thread* kernelContext_15)
{
    int width_4 = int(kernelContext_15->u_0->colorB_0.x);
    int _S104 = index_5 % width_4;

#line 568
    int _S105 = index_5 / width_4;

#line 568
    int3 _S106 = int3(_S104, _S105, int(0));

#line 568
    return ((kernelContext_15->coverageTexture_0).read(vec<uint,2>(((_S106)).xy), uint(((_S106)).z)).x);
}


#line 582
float maskOpacity_0(float t_3, KernelContext_0 thread* kernelContext_16)
{
    int count_1 = int(kernelContext_16->u_0->flags_0.w);
    if(t_3 != t_3)
    {

#line 585
        float _S107 = maskStopOpacity_0(count_1 - int(1), kernelContext_16);

#line 585
        return _S107;
    }

#line 585
    int low_1 = int(0);

#line 585
    int high_1 = count_1;


    for(;;)
    {

#line 588
        if(low_1 < high_1)
        {
        }
        else
        {

#line 588
            break;
        }
        int middle_1 = (low_1 + high_1) / int(2);

#line 590
        float _S108 = maskStopOffset_0(middle_1, kernelContext_16);
        if(_S108 <= t_3)
        {

#line 591
            low_1 = middle_1 + int(1);

#line 591
        }
        else
        {

#line 591
            high_1 = middle_1;

#line 591
        }

#line 588
    }

#line 593
    int at_1 = low_1 - int(1);
    if(at_1 < int(0))
    {

#line 594
        float _S109 = maskStopOpacity_0(int(0), kernelContext_16);

#line 594
        return _S109;
    }

#line 595
    int _S110 = count_1 - int(1);

#line 595
    if(at_1 == _S110)
    {

#line 595
        float _S111 = maskStopOpacity_0(_S110, kernelContext_16);

#line 595
        return _S111;
    }

#line 595
    float _S112 = maskStopOffset_0(at_1, kernelContext_16);

    int _S113 = at_1 + int(1);

#line 597
    float _S114 = maskStopOffset_0(_S113, kernelContext_16);

#line 597
    float _S115 = maskStopOpacity_0(at_1, kernelContext_16);

#line 597
    float _S116 = maskStopOpacity_0(_S113, kernelContext_16);


    return _S115 + (_S116 - _S115) * saturate((t_3 - _S112) / (_S114 - _S112));
}


#line 600
struct pixelOutput_7
{
    float4 output_8 [[color(0)]];
};


#line 611
[[fragment]] pixelOutput_7 opacity_mask_composite(float4 position_7 [[position]], DrawUniforms_0 constant* u_9 [[buffer(0)]], texture2d<float, access::sample> colorTexture_9 [[texture(1)]], texture2d<float, access::sample> coverageTexture_9 [[texture(0)]], sampler textureSampler_9 [[sampler(0)]])
{

#line 611
    thread KernelContext_0 kernelContext_17;

#line 611
    (&kernelContext_17)->u_0 = u_9;

#line 611
    (&kernelContext_17)->colorTexture_0 = colorTexture_9;

#line 611
    (&kernelContext_17)->coverageTexture_0 = coverageTexture_9;

#line 611
    (&kernelContext_17)->textureSampler_0 = textureSampler_9;

    float2 pixel_5 = position_7.xy;

    float _S117 = pixel_5.x;

#line 615
    float _S118 = pixel_5.y;

#line 614
    float2 local_3 = float2(_S117 * u_9->inv0_0.x + _S118 * u_9->inv0_0.y + u_9->inv0_0.z, _S117 * u_9->inv1_0.x + _S118 * u_9->inv1_0.y + u_9->inv1_0.z);

#line 620
    float edge_0 = clamp(0.5f - sdRoundedRect_0(local_3 - u_9->rect_0.xy, u_9->rect_0.zw, float4(0.0f, 0.0f, 0.0f, 0.0f)) * u_9->inv0_0.w, 0.0f, 1.0f);
    if(edge_0 <= 0.0f)
    {

#line 621
        discard_fragment();

#line 621
    }

    int3 _S119 = int3(int2(pixel_5), int(0));

#line 623
    float4 texel_3 = (((&kernelContext_17)->colorTexture_0).read(vec<uint,2>(((_S119)).xy), uint(((_S119)).z)));
    if((texel_3.w) <= 0.0f)
    {

#line 624
        discard_fragment();

#line 624
    }

    float _S120 = (&kernelContext_17)->u_0->colorA_0.w * edge_0;

#line 626
    float _S121 = maskParameter_0(local_3, &kernelContext_17);

#line 626
    float _S122 = maskOpacity_0(_S121, &kernelContext_17);

#line 626
    float alpha_2 = _S120 * _S122;

#line 626
    float alpha_3;
    if(((&kernelContext_17)->u_0->flags_0.z) > 0.5f)
    {

#line 627
        alpha_3 = alpha_2 * clamp(0.5f - sdRoundedRect_0(pixel_5 - (&kernelContext_17)->u_0->clipRect_0.xy, (&kernelContext_17)->u_0->clipRect_0.zw, (&kernelContext_17)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 627
    }
    else
    {

#line 627
        alpha_3 = alpha_2;

#line 627
    }

#line 634
    if(!(alpha_3 > 0.0f))
    {

#line 634
        discard_fragment();

#line 634
    }

#line 634
    pixelOutput_7 _S123 = { texel_3 * float4(min(alpha_3, 1.0f))  };

    return _S123;
}

