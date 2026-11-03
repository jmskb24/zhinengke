<template>
  <div class="base"> </div>
</template>
<script lang="ts" setup>
import { reactive, onMounted, ref, computed, watchEffect } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useUserStore } from '@/store/modules/user'
interface Istate {}
//数据
const state = reactive({
  // 表单组
  FormGroup: {
    deviceForm: {
      editForm: {
        formData: {},
        rules: {}
      },
      queryForm: {
        formData: {},
        rules: {}
      },
      addForm: {
        formData: {},
        rules: {}
      }
    }
  },

  // 列表组
  ListGroup: {
    deviceList: {
      list: [],
      pagination: {
        pageSize: 10,
        pageNum: 1,
        total: 0
      }
    }
  },

  // 图表组
  chartGroup: {},

  // 模态框
  modal: {
    editDialog: {
      isShow: false,
      title: ''
    },
    addDialog: {
      isShow: false,
      title: ''
    },
    deleteDialog: {
      isShow: false,
      title: ''
    }
  },

  // 路由
  route: {
    path: computed(() => {
      const route = useRoute()
      return route.path
    }),
    params: computed(() => {
      const route = useRoute()
      return route.params
    }),
    query: computed(() => {
      const route = useRoute()
      return route.query
    })
  },

  // 存储
  store: {
    user: computed(() => {
      const userStore = useUserStore()
      return userStore.getUser
    }),
    roles: computed(() => {
      const userStore = useUserStore()
      return userStore.getRoles
    }),
    permissions: computed(() => {
      const userStore = useUserStore()
      return userStore.getPermissions
    })
  },

  // 其他
  other: {}
})
const props = withDefaults(defineProps({}), {})
//监听
watchEffect(() => {})
//方法
const methods = {
  apiController: {},
  routeController: {},
  modalController: {}
}
</script>
